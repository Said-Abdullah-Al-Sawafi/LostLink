using LostLink.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace LostLink.Services;

public enum Outcome { Ok, NotFound, Forbidden, Conflict }

// What a write did. MVC turns it into a message or an error page, the Web API into a status code.
public record Result(Outcome Outcome, string Message = "", int Id = 0)
{
    public bool Succeeded => Outcome == Outcome.Ok;
    public static Result Ok(int id) => new(Outcome.Ok, Id: id);
    public static readonly Result NotFound = new(Outcome.NotFound, "That record does not exist.");
    public static readonly Result Forbidden = new(Outcome.Forbidden, "That record belongs to another account.");
    public static Result Conflict(string message) => new(Outcome.Conflict, message);
}

public abstract class DataService(LostLinkContext db, IMemoryCache cache, ILogger logger)
{
    protected const string CountsKey = "DashboardCounts";
    private const int DuplicateIndexKey = 2601, DuplicateConstraintKey = 2627;

    protected LostLinkContext Db { get; } = db;
    protected IMemoryCache Cache { get; } = cache;

    // Saves tracked changes. Returns null on success, or a message the user can act on.
    protected async Task<Result?> SaveAsync(string duplicateMessage = "That record already exists.")
    {
        try
        {
            await Db.SaveChangesAsync();
            Cache.Remove(CountsKey);
            return null;
        }
        catch (DbUpdateException ex)
        {
            if (ex.InnerException is SqlException { Number: DuplicateIndexKey or DuplicateConstraintKey })
                return Result.Conflict(duplicateMessage);
            logger.LogError(ex, "The database rejected a change");
            return Result.Conflict("The change could not be saved. Check the values and try again.");
        }
    }
}
