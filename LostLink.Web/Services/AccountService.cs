using LostLink.Data;
using LostLink.Models;
using LostLink.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace LostLink.Services;

// Sign-in, registration and the administrator's user management.
public class AccountService(LostLinkContext db, IPasswordHasher<string> hasher, IMemoryCache cache,
    ILogger<AccountService> logger) : DataService(db, cache, logger)
{
    private const string DuplicateAccount = "That username or email is already registered.";

    // Returns the account when the password is right, otherwise null.
    public async Task<AppUser?> CheckPasswordAsync(string username, string password)
    {
        var name = username.Trim();
        var user = await Db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Username == name);
        if (user is null || user.PasswordHash.Length == 0) return null;
        return hasher.VerifyHashedPassword(user.Username, user.PasswordHash, password)
            == PasswordVerificationResult.Failed ? null : user;
    }

    // Checked on every signed-in page request, so a deleted or demoted user loses access at once.
    public Task<bool> IsCurrentAsync(int id, bool isAdmin) =>
        Db.Users.AnyAsync(u => u.Id == id && u.IsAdmin == isAdmin);

    public async Task<Result> AddAsync(RegisterForm form, bool isAdmin = false)
    {
        var user = new AppUser
        {
            Username = form.Username,
            PasswordHash = hasher.HashPassword(form.Username, form.Password),
            Email = form.Email.Trim(),
            Phone = form.Phone.Trim(),
            IsAdmin = isAdmin
        };
        Db.Users.Add(user);
        return await SaveAsync(DuplicateAccount) ?? Result.Ok(user.Id);
    }

    public Task<List<UserRow>> SearchAsync(string? q)
    {
        IQueryable<AppUser> query = Db.Users;
        if (!string.IsNullOrWhiteSpace(q))
        {
            var text = q.Trim();
            query = query.Where(u => u.Username.Contains(text) || u.Email.Contains(text) || u.Phone.Contains(text));
        }
        return query.OrderBy(u => u.Username)
            .Select(u => new UserRow(u.Id, u.Username, u.Email, u.Phone, u.IsAdmin,
                u.LostItems.Count + u.FoundItems.Count, u.Claims.Count))
            .ToListAsync();
    }

    public Task<AppUser?> GetAsync(int id) => Db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == id);

    public async Task<Result> UpdateAsync(EditUserForm form, int currentUserId)
    {
        var user = await Db.Users.FindAsync(form.Id);
        if (user is null) return Result.NotFound;
        if (user.Id == currentUserId && !form.IsAdmin)
            return Result.Conflict("You cannot remove your own administrator access.");

        user.Email = form.Email.Trim();
        user.Phone = form.Phone.Trim();
        user.IsAdmin = form.IsAdmin;
        return await SaveAsync(DuplicateAccount) ?? Result.Ok(user.Id);
    }

    public async Task<Result> DeleteAsync(int id, int currentUserId)
    {
        if (id == currentUserId) return Result.Conflict("You cannot delete the account you are signed in with.");
        var user = await Db.Users.FindAsync(id);
        if (user is null) return Result.NotFound;
        if (await Db.LostItems.AnyAsync(l => l.UserId == id) || await Db.FoundItems.AnyAsync(f => f.UserId == id)
            || await Db.Claims.AnyAsync(c => c.UserId == id))
            return Result.Conflict("This account has reports or claims, so it cannot be deleted.");

        Db.Users.Remove(user);
        return await SaveAsync() ?? Result.Ok(id);
    }

    // Used by the --set-demo-password command for the sample accounts in Database/Setup.sql.
    public async Task<bool> SetDemoPasswordAsync(string username, string password)
    {
        string[] demoAccounts = ["campus-admin", "campus-student", "campus-finder"];
        var user = await Db.Users.SingleOrDefaultAsync(u => u.Username == username);
        if (user is null || !demoAccounts.Contains(user.Username)) return false;
        user.PasswordHash = hasher.HashPassword(user.Username, password);
        return await SaveAsync() is null;
    }
}
