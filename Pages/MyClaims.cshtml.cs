using System.Security.Claims;
using LostLink.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace LostLink.Pages;

[Authorize]
public class MyClaimsModel(LostLinkStore store, ILogger<MyClaimsModel> logger) : PageModel
{
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    public IReadOnlyList<Models.Claim> Claims { get; private set; } = [];

    public void OnGet() => Claims = store.MyClaims(UserId);

    public IActionResult OnPostWithdraw(int id)
    {
        try
        {
            if (!store.WithdrawClaim(id, UserId)) return NotFound();
            TempData["Success"] = "Your pending claim was withdrawn.";
        }
        catch (SqlException ex)
        {
            logger.LogError(ex, "Could not withdraw claim {ClaimId}", id);
            TempData["Error"] = "Could not withdraw the claim. Please try again.";
        }
        return RedirectToPage();
    }
}
