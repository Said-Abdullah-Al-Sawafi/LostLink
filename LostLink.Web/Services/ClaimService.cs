using System.Data;
using LostLink.Data;
using LostLink.Models;
using LostLink.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace LostLink.Services;

// Ownership claims: members submit, change and withdraw them, administrators decide them.
public class ClaimService(LostLinkContext db, IMemoryCache cache, ILogger<ClaimService> logger)
    : DataService(db, cache, logger)
{
    // userId null searches everyone's claims (the administrator's claims desk).
    public Task<List<Claim>> SearchAsync(string? q, ClaimStatus? status, int? userId)
    {
        IQueryable<Claim> query = Db.Claims.AsNoTracking().Include(c => c.FoundItem);
        if (userId is not null) query = query.Where(c => c.UserId == userId);
        if (status is not null) query = query.Where(c => c.Status == status);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var text = q.Trim();
            query = query.Where(c => c.ClaimantName.Contains(text) || c.ClaimantEmail.Contains(text)
                || c.FoundItem!.Colour.Contains(text) || c.FoundItem.Location.Contains(text)
                || (c.FoundItem.Brand != null && c.FoundItem.Brand.Contains(text)));
        }
        return query.OrderByDescending(c => c.SubmittedAt).ToListAsync();
    }

    public Task<Claim?> GetOwnAsync(int id, int userId) =>
        Db.Claims.AsNoTracking().Include(c => c.FoundItem)
            .SingleOrDefaultAsync(c => c.Id == id && c.UserId == userId);

    // Handover details are only for the claimant, the finder and administrators.
    public Task<Claim?> ApprovedForAsync(int foundItemId, int? viewerId, bool isAdmin) =>
        Db.Claims.AsNoTracking().SingleOrDefaultAsync(c => c.FoundItemId == foundItemId
            && c.Status == ClaimStatus.Approved
            && (isAdmin || c.UserId == viewerId || c.FoundItem!.UserId == viewerId));

    public Task<List<LostItem>> LinkableReportsAsync(int userId) =>
        Db.LostItems.AsNoTracking().Where(l => l.UserId == userId && l.Status == ItemStatus.Active)
            .OrderByDescending(l => l.ReportedAt).ToListAsync();

    public async Task<Result> AddAsync(ClaimForm form, int userId)
    {
        await using var transaction = await Db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var found = await Db.FoundItems.SingleOrDefaultAsync(f => f.Id == form.FoundItemId);
        if (found is null) return Result.NotFound;
        if (found.UserId == userId) return Result.Conflict("You reported this item, so you cannot claim it.");
        if (found.Status != ItemStatus.Active) return Result.Conflict("This item is no longer accepting claims.");
        if (await CheckLostLinkAsync(form.LostItemId, userId) is { } problem) return problem;

        var claim = new Claim { UserId = userId, FoundItemId = found.Id };
        Copy(form, claim);
        Db.Claims.Add(claim);
        if (await SaveAsync("You already have a pending claim for this item.") is { } error) return error;
        await transaction.CommitAsync();
        return Result.Ok(claim.Id);
    }

    public async Task<Result> UpdateAsync(int id, ClaimForm form, int userId)
    {
        await using var transaction = await Db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var claim = await Db.Claims.SingleOrDefaultAsync(c => c.Id == id && c.UserId == userId);
        if (claim is null) return Result.NotFound;
        if (claim.Status != ClaimStatus.Pending) return AlreadyDecided;
        if (await CheckLostLinkAsync(form.LostItemId, userId) is { } problem) return problem;

        Copy(form, claim);
        if (await SaveAsync() is { } error) return error;
        await transaction.CommitAsync();
        return Result.Ok(id);
    }

    public async Task<Result> WithdrawAsync(int id, int userId)
    {
        await using var transaction = await Db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var claim = await Db.Claims.SingleOrDefaultAsync(c => c.Id == id && c.UserId == userId);
        if (claim is null) return Result.NotFound;
        if (claim.Status != ClaimStatus.Pending) return AlreadyDecided;

        Db.Claims.Remove(claim);
        if (await SaveAsync() is { } error) return error;
        await transaction.CommitAsync();
        return Result.Ok(id);
    }

    // Approval also marks both reports as matched and rejects the other pending claims.
    public async Task<Result> DecideAsync(int id, bool approve)
    {
        await using var transaction = await Db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var claim = await Db.Claims.Include(c => c.FoundItem).Include(c => c.LostItem)
            .SingleOrDefaultAsync(c => c.Id == id);
        if (claim is null) return Result.NotFound;
        if (claim.Status != ClaimStatus.Pending) return AlreadyDecided;

        if (approve)
        {
            if (claim.FoundItem!.Status != ItemStatus.Active)
                return Result.Conflict("This item has already been matched to an owner.");

            claim.Status = ClaimStatus.Approved;
            claim.FoundItem.Status = ItemStatus.Matched;
            if (claim.LostItem is { Status: ItemStatus.Active }) claim.LostItem.Status = ItemStatus.Matched;

            var others = await Db.Claims.Where(c => c.FoundItemId == claim.FoundItemId
                && c.Id != id && c.Status == ClaimStatus.Pending).ToListAsync();
            foreach (var other in others) other.Status = ClaimStatus.Rejected;
        }
        else
        {
            claim.Status = ClaimStatus.Rejected;
        }

        if (await SaveAsync() is { } error) return error;
        await transaction.CommitAsync();
        return Result.Ok(id);
    }

    private static readonly Result AlreadyDecided = Result.Conflict("This claim is no longer pending.");

    private async Task<Result?> CheckLostLinkAsync(int? lostItemId, int userId)
    {
        if (lostItemId is null) return null;
        var usable = await Db.LostItems.AnyAsync(l =>
            l.Id == lostItemId && l.UserId == userId && l.Status == ItemStatus.Active);
        return usable ? null : Result.Conflict("Link one of your own active lost reports, or leave it empty.");
    }

    private static void Copy(ClaimForm form, Claim claim)
    {
        claim.LostItemId = form.LostItemId;
        claim.ClaimantName = form.ClaimantName.Trim();
        claim.ClaimantEmail = form.ClaimantEmail.Trim();
        claim.AnswerGiven = form.AnswerGiven.Trim();
    }
}
