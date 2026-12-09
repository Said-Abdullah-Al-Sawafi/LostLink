using LostLink.Models;
using LostLink.Data;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LostLink.Pages;

public class MatchCentreModel(LostLinkStore store) : PageModel
{
    public List<MatchResult> Pairs { get; private set; } = new();

    public void OnGet()
    {
        var found = store.FoundItems.Where(f => f.Status == ItemStatus.Active).ToList();
        Pairs = store.LostItems
            .Where(l => l.Status == ItemStatus.Active)
            .SelectMany(l => found.Select(f => MatchEngine.Score(l, f)))
            .Where(m => m.Level != MatchLevel.None)
            .OrderByDescending(m => m.Score)
            .ToList();
    }
}
