using LostLink.Models;

namespace LostLink.ViewModels;

// Search criteria, bound from the query string by the MVC pages and the Web API.
public class ReportSearch
{
    public string? Q { get; set; }
    public ItemCategory? Category { get; set; }
    public ItemStatus? Status { get; set; }
    public bool Mine { get; set; }
}

public class ReportListPage<T>
{
    public required ReportSearch Search { get; init; }
    public required IReadOnlyList<T> Items { get; init; }
}

public class BrowsePage
{
    public string? Q { get; init; }
    public string? Kind { get; init; }
    public ItemCategory? Category { get; init; }
    public required IReadOnlyList<ReportDirectoryEntry> Rows { get; init; }
}

public class LostItemPage
{
    public required LostItem Item { get; init; }
    public required IReadOnlyList<MatchResult> Matches { get; init; }
    public bool CanManage { get; init; }
}

public class FoundItemPage
{
    public required FoundItem Item { get; init; }
    public required IReadOnlyList<MatchResult> Matches { get; init; }
    public Claim? ApprovedClaim { get; init; }      // only set for people allowed to see it
    public bool IsOwner { get; init; }
    public bool CanManage { get; init; }
}

public record DashboardCounts(int Lost, int Found, int Reunited);

public class DashboardPage
{
    public required DashboardCounts Counts { get; init; }
    public required IReadOnlyList<LostItem> LatestLost { get; init; }
    public required IReadOnlyList<FoundItem> LatestFound { get; init; }
    public int? LastLostReportId { get; init; }
    public long HomeVisits { get; init; }
}

public class ClaimsPage
{
    public string? Q { get; init; }
    public ClaimStatus? Status { get; init; }
    public required IReadOnlyList<Claim> Claims { get; init; }
}

public class UsersPage
{
    public string? Q { get; init; }
    public required IReadOnlyList<UserRow> Users { get; init; }
}

public record UserRow(int Id, string Username, string Email, string Phone, bool IsAdmin, int Reports, int Claims);
