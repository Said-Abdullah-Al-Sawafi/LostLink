using LostLink.Models;
using LostLink.Data;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LostLink.Pages;

[Authorize]
public class ReportFoundModel(LostLinkStore store, ILogger<ReportFoundModel> logger) : PageModel
{

    [BindProperty, BindRequired]
    public FoundItem Found { get; set; } = new();

    public void OnGet() => Found.DateFound = DateTime.Today;

    // AJAX: /ReportFound?handler=Preview&category=...&colour=...
    public JsonResult OnGetPreview(ItemCategory category, string colour, string brand,
                                   string location, DateTime dateFound, string description)
    {
        var draft = new FoundItem
        {
            Category = category,
            Colour = colour ?? "",
            Brand = brand ?? "",
            Location = location ?? "",
            DateFound = dateFound == default ? DateTime.Today : dateFound,
            Description = description ?? ""
        };

        var matches = store.LostItems
            .Where(l => l.Status == ItemStatus.Active)
            .Select(l => MatchEngine.Score(l, draft))
            .Where(m => m.Level != MatchLevel.None)
            .OrderByDescending(m => m.Score)
            .Take(3)
            .Select(m => new
            {
                score = m.Score,
                level = m.Level.ToString(),
                reasons = m.Reasons,
                lostSummary = m.Lost.Summary()
            });

        return new JsonResult(matches.ToList());
    }

    public IActionResult OnPost()
    {
        if (Found.DateFound.Date > DateTime.Today)
            ModelState.AddModelError("Found.DateFound", "Choose today or an earlier date.");
        if (!ModelState.IsValid) return Page();

        try
        {
            Found.Id = store.AddFound(Found, int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!));
            TempData["Success"] = $"Found report #{Found.Id} registered. " +
                "If someone claims it, they must answer your secret question.";
            return RedirectToPage("Details", new { kind = "found", id = Found.Id });
        }
        catch (Microsoft.Data.SqlClient.SqlException ex)
        {
            logger.LogError(ex, "Saving found item failed");
            ModelState.AddModelError("", "We could not save your report. " +
                "Please check the values and try again.");
            return Page();
        }
    }
}
