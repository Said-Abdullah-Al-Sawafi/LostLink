using LostLink.Data;
using LostLink.Models;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LostLink.Pages;

public class IndexModel(LostLinkStore store, ApplicationState state) : PageModel
{
    public int LostCount { get; private set; }
    public int FoundCount { get; private set; }
    public int ReunitedCount { get; private set; }
    public long HomeVisits { get; private set; }
    public int? LastLostReportId { get; private set; }
    public List<LostItem> LatestLost { get; private set; } = [];
    public List<FoundItem> LatestFound { get; private set; } = [];

    public void OnGet()
    {
        (LostCount, FoundCount, ReunitedCount) = store.DashboardCounts();
        HomeVisits = state.RecordHomeVisit();
        LastLostReportId = HttpContext.Session.GetInt32("LastLostReportId");
        LatestLost = store.LostItems.OrderByDescending(l => l.ReportedAt).Take(3).ToList();
        LatestFound = store.FoundItems.OrderByDescending(f => f.ReportedAt).Take(3).ToList();
    }
}
