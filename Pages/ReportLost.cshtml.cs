using LostLink.Models;
using LostLink.Data;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LostLink.Pages;

[Authorize]
public class ReportLostModel(LostLinkStore store, ILogger<ReportLostModel> logger) : PageModel
{
    [BindProperty, BindRequired]
    public LostItem Lost { get; set; } = new();

    public void OnGet() => Lost.DateLost = DateTime.Today;

    public IActionResult OnPost()
    {
        if (Lost.DateLost.Date > DateTime.Today)
            ModelState.AddModelError("Lost.DateLost", "Choose today or an earlier date.");
        if (!ModelState.IsValid) return Page();      // server-side validation

        try
        {
            Lost.Id = store.AddLost(Lost, int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!));
            HttpContext.Session.SetInt32("LastLostReportId", Lost.Id);
            TempData["Success"] =
                $"Lost report #{Lost.Id} registered. We will score it against every found item.";
            return RedirectToPage("Details", new { kind = "lost", id = Lost.Id });
        }
        catch (Microsoft.Data.SqlClient.SqlException ex)
        {
            logger.LogError(ex, "Saving lost item failed");
            ModelState.AddModelError("", "We could not save your report. " +
                "Please check the values and try again.");
            return Page();
        }
    }
}
