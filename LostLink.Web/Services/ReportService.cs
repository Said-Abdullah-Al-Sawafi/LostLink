using System.Data;
using LostLink.Data;
using LostLink.Models;
using LostLink.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace LostLink.Services;

// Lost and found reports: search, add, update, delete and matching.
public class ReportService(LostLinkContext db, IMemoryCache cache, ILogger<ReportService> logger)
    : DataService(db, cache, logger)
{
    // ---------- search ----------

    public Task<List<LostItem>> SearchLostAsync(ReportSearch search, int? userId)
    {
        IQueryable<LostItem> query = Db.LostItems.AsNoTracking();
        if (search.Mine) query = query.Where(l => l.UserId == userId);
        if (search.Category is not null) query = query.Where(l => l.Category == search.Category);
        if (search.Status is not null) query = query.Where(l => l.Status == search.Status);
        if (!string.IsNullOrWhiteSpace(search.Q))
        {
            var text = search.Q.Trim();
            query = query.Where(l => l.Description.Contains(text) || l.Location.Contains(text)
                || l.Colour.Contains(text) || (l.Brand != null && l.Brand.Contains(text)));
        }
        return query.OrderByDescending(l => l.DateLost).ThenByDescending(l => l.Id).ToListAsync();
    }

    public Task<List<FoundItem>> SearchFoundAsync(ReportSearch search, int? userId)
    {
        IQueryable<FoundItem> query = Db.FoundItems.AsNoTracking();
        if (search.Mine) query = query.Where(f => f.UserId == userId);
        if (search.Category is not null) query = query.Where(f => f.Category == search.Category);
        if (search.Status is not null) query = query.Where(f => f.Status == search.Status);
        if (!string.IsNullOrWhiteSpace(search.Q))
        {
            var text = search.Q.Trim();
            query = query.Where(f => f.Description.Contains(text) || f.Location.Contains(text)
                || f.Colour.Contains(text) || (f.Brand != null && f.Brand.Contains(text)));
        }
        return query.OrderByDescending(f => f.DateFound).ThenByDescending(f => f.Id).ToListAsync();
    }

    // Reads the dbo.ReportDirectory view.
    public Task<List<ReportDirectoryEntry>> BrowseAsync(string? q, bool? isLost, ItemCategory? category)
    {
        IQueryable<ReportDirectoryEntry> query = Db.ReportDirectory;
        if (isLost is not null) query = query.Where(r => r.IsLost == isLost);
        if (category is not null) query = query.Where(r => r.Category == category);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var text = q.Trim();
            query = query.Where(r => r.Location.Contains(text) || r.Colour.Contains(text)
                || (r.Brand != null && r.Brand.Contains(text)));
        }
        return query.OrderByDescending(r => r.ItemDate).ThenByDescending(r => r.Id).ToListAsync();
    }

    public Task<LostItem?> GetLostAsync(int id) =>
        Db.LostItems.AsNoTracking().SingleOrDefaultAsync(l => l.Id == id);

    public Task<FoundItem?> GetFoundAsync(int id) =>
        Db.FoundItems.AsNoTracking().SingleOrDefaultAsync(f => f.Id == id);

    public async Task<DashboardCounts> CountsAsync() => (await Cache.GetOrCreateAsync(CountsKey, async entry =>
    {
        entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30);
        return new DashboardCounts(await Db.LostItems.CountAsync(), await Db.FoundItems.CountAsync(),
            await Db.Claims.CountAsync(c => c.Status == ClaimStatus.Approved));
    }))!;

    public Task<List<LostItem>> LatestLostAsync() =>
        Db.LostItems.AsNoTracking().OrderByDescending(l => l.ReportedAt).Take(3).ToListAsync();

    public Task<List<FoundItem>> LatestFoundAsync() =>
        Db.FoundItems.AsNoTracking().OrderByDescending(f => f.ReportedAt).Take(3).ToListAsync();

    // ---------- matching ----------

    public async Task<List<MatchResult>> MatchesForAsync(LostItem lost) =>
        Rank((await ActiveFoundAsync()).Select(found => MatchEngine.Score(lost, found)));

    public async Task<List<MatchResult>> MatchesForAsync(FoundItem found) =>
        Rank((await ActiveLostAsync()).Select(lost => MatchEngine.Score(lost, found)));

    public async Task<List<MatchResult>> AllMatchesAsync()
    {
        var found = await ActiveFoundAsync();
        return Rank((await ActiveLostAsync()).SelectMany(l => found.Select(f => MatchEngine.Score(l, f))));
    }

    private Task<List<LostItem>> ActiveLostAsync() =>
        Db.LostItems.AsNoTracking().Where(l => l.Status == ItemStatus.Active).ToListAsync();

    private Task<List<FoundItem>> ActiveFoundAsync() =>
        Db.FoundItems.AsNoTracking().Where(f => f.Status == ItemStatus.Active).ToListAsync();

    private static List<MatchResult> Rank(IEnumerable<MatchResult> matches) =>
        matches.Where(m => m.Level != MatchLevel.None).OrderByDescending(m => m.Score).ToList();

    // ---------- lost reports: add, update, delete ----------

    public async Task<Result> AddLostAsync(LostItemForm form, int userId)
    {
        var item = new LostItem { UserId = userId };
        form.CopyTo(item);
        Db.LostItems.Add(item);
        return await SaveAsync() ?? Result.Ok(item.Id);
    }

    public async Task<Result> UpdateLostAsync(int id, LostItemForm form, int userId, bool isAdmin)
    {
        await using var transaction = await Db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var item = await Db.LostItems.SingleOrDefaultAsync(l => l.Id == id);
        if (CheckEditable(item?.UserId, item?.Status, userId, isAdmin) is { } problem) return problem;

        form.CopyTo(item!);
        if (await SaveAsync() is { } error) return error;
        await transaction.CommitAsync();
        return Result.Ok(id);
    }

    public async Task<Result> DeleteLostAsync(int id, int userId, bool isAdmin)
    {
        await using var transaction = await Db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var item = await Db.LostItems.Include(l => l.Claims).SingleOrDefaultAsync(l => l.Id == id);
        if (CheckEditable(item?.UserId, item?.Status, userId, isAdmin) is { } problem) return problem;

        // The link from a claim to a lost report is optional, so the claim itself survives.
        foreach (var claim in item!.Claims) claim.LostItemId = null;
        Db.LostItems.Remove(item);
        if (await SaveAsync() is { } error) return error;
        await transaction.CommitAsync();
        return Result.Ok(id);
    }

    // ---------- found reports: add, update, delete ----------

    public async Task<Result> AddFoundAsync(FoundItemForm form, int userId)
    {
        var item = new FoundItem { UserId = userId };
        form.CopyTo(item);
        Db.FoundItems.Add(item);
        return await SaveAsync() ?? Result.Ok(item.Id);
    }

    public async Task<Result> UpdateFoundAsync(int id, FoundItemForm form, int userId, bool isAdmin)
    {
        await using var transaction = await Db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var item = await Db.FoundItems.Include(f => f.Claims).SingleOrDefaultAsync(f => f.Id == id);
        if (CheckEditable(item?.UserId, item?.Status, userId, isAdmin) is { } problem) return problem;
        if (HasPendingClaim(item!)) return PendingClaimConflict;

        form.CopyTo(item!);
        if (await SaveAsync() is { } error) return error;
        await transaction.CommitAsync();
        return Result.Ok(id);
    }

    public async Task<Result> DeleteFoundAsync(int id, int userId, bool isAdmin)
    {
        await using var transaction = await Db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var item = await Db.FoundItems.Include(f => f.Claims).SingleOrDefaultAsync(f => f.Id == id);
        if (CheckEditable(item?.UserId, item?.Status, userId, isAdmin) is { } problem) return problem;
        if (HasPendingClaim(item!)) return PendingClaimConflict;

        Db.Claims.RemoveRange(item!.Claims);        // only rejected claims can be left here
        Db.FoundItems.Remove(item);
        if (await SaveAsync() is { } error) return error;
        await transaction.CommitAsync();
        return Result.Ok(id);
    }

    private static readonly Result PendingClaimConflict =
        Result.Conflict("Someone has claimed this item. An administrator must decide the claim first.");

    private static bool HasPendingClaim(FoundItem item) => item.Claims.Any(c => c.Status == ClaimStatus.Pending);

    private static Result? CheckEditable(int? ownerId, ItemStatus? status, int userId, bool isAdmin)
    {
        if (ownerId is null) return Result.NotFound;
        if (ownerId != userId && !isAdmin) return Result.Forbidden;
        return status == ItemStatus.Active ? null
            : Result.Conflict("This report is part of an approved handover and can no longer be changed.");
    }
}
