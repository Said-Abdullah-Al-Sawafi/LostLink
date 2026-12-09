using LostLink.Models;
using LostLink.Data;
using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LostLink.Pages;

// One page serves both kinds: /Details?kind=found&id=2 (found report + claim form)
// and /Details?kind=lost&id=1 (lost report + matching found items).
public class DetailsModel(LostLinkStore store, ILogger<DetailsModel> logger) : PageModel
{
    [BindProperty, BindRequired]
    public Claim ClaimInput { get; set; } = new();

    [BindProperty]
    public bool LinkLastLostReport { get; set; }

    public int? LastLostReportId => UserId.HasValue ? HttpContext.Session.GetInt32("LastLostReportId") : null;

    public LostItem? Lost { get; private set; }
    public FoundItem? Found { get; private set; }
    public List<MatchResult> Matches { get; private set; } = new();
    public Claim? ApprovedClaim { get; private set; }
    private int? UserId => int.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;
    public bool ClaimApproved => ApprovedClaim is not null;

    public IActionResult OnGet(string kind = "lost", int id = 0)
    {
        if (kind == "found")
        {
            if (!LoadFound(id)) return NotFound();
        }
        else
        {
            Lost = store.GetLost(id);
            if (Lost is null) return NotFound();

            Matches = store.FoundItems
                .Where(f => f.Status == ItemStatus.Active)
                .Select(f => MatchEngine.Score(Lost, f))
                .Where(m => m.Level != MatchLevel.None)
                .OrderByDescending(m => m.Score)
                .ToList();
        }
        return Page();
    }

    public IActionResult OnPostClaim(int id)
    {
        if (UserId is not int userId) return Challenge();
        var found = store.GetFound(id);
        if (found is null || !found.CanAcceptClaims()) return NotFound();

        if (!ModelState.IsValid)
        {
            // redisplay the whole page with the validation errors
            LoadFound(id);
            return Page();
        }

        try
        {
            ClaimInput.FoundItemId = id;
            ClaimInput.LostItemId = LinkLastLostReport ? LastLostReportId : null;
            if (store.AddClaim(ClaimInput, userId) == 0)
            {
                TempData["Error"] = "That item is unavailable or belongs to your account.";
                return RedirectToPage(new { kind = "found", id });
            }
            TempData["Success"] = "Claim submitted. An administrator will verify " +
                "your answer and get in touch.";
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            TempData["Error"] = "You already have a pending claim for this item.";
        }
        catch (SqlException ex)
        {
            logger.LogError(ex, "Could not submit claim for found report {ReportId}", id);
            TempData["Error"] = "Could not submit the claim. Please try again.";
        }
        return RedirectToPage(new { kind = "found", id });
    }

    private bool LoadFound(int id)
    {
        Found = store.GetFound(id);
        if (Found is null) return false;

        Matches = store.LostItems
            .Where(l => l.Status == ItemStatus.Active)
            .Select(l => MatchEngine.Score(l, Found))
            .Where(m => m.Level != MatchLevel.None)
            .OrderByDescending(m => m.Score)
            .ToList();

        ApprovedClaim = store.ApprovedClaim(id, UserId, User.IsInRole("Admin"));
        return true;
    }
}
