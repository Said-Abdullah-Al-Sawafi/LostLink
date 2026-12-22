namespace LostLink.Remote.Models;

public class ReportSearch
{
    public string? Q { get; set; }
    public ItemCategory? Category { get; set; }
    public ItemStatus? Status { get; set; }
    public bool Mine { get; set; }
}

public record ReportListPage<T>(ReportSearch Search, IReadOnlyList<T> Items);
public record ItemPage<T>(T Item, IReadOnlyList<Match> Matches);
public record ClaimsPage(string? Q, ClaimStatus? Status, IReadOnlyList<Claim> Claims);

// One line of the "Requests sent to the Web API" list under each page.
public record ApiCall(string Method, string Url, int? StatusCode, string? Reason);
