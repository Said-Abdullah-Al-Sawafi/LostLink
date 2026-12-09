using LostLink.Data;
using LostLink.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace LostLink.Pages;

[Authorize(Roles = "Admin")]
public class ClaimsModel(LostLinkStore store, ILogger<ClaimsModel> logger) : PageModel
{
    public List<Claim> Pending { get; private set; } = [];
    public Dictionary<int, FoundItem> FoundByClaim { get; } = [];

    public void OnGet()
    {
        Pending = store.PendingClaims();
        foreach (var claim in Pending)
            FoundByClaim[claim.Id] = store.GetFound(claim.FoundItemId)!;
    }

    public IActionResult OnPostApprove(int id) => Decide(id, true);
    public IActionResult OnPostReject(int id) => Decide(id, false);

    private IActionResult Decide(int id, bool approve)
    {
        try
        {
            if (!store.DecideClaim(id, approve))
                TempData["Error"] = "This claim is no longer pending.";
            else
                TempData["Success"] = approve ? "Claim approved." : "Claim rejected.";
        }
        catch (SqlException ex)
        {
            logger.LogError(ex, "Claim decision failed for claim {ClaimId}", id);
            TempData["Error"] = "Could not update the claim. Please try again.";
        }
        return RedirectToPage();
    }
}
