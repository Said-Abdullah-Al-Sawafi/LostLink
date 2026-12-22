using LostLink.Models;
using LostLink.Services;
using LostLink.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace LostLink.Controllers;

// Members search, submit, change and withdraw their own claims.
[Authorize]
[AutoValidateAntiforgeryToken]
public class ClaimsController(ClaimService claims, ReportService reports) : Controller
{
    // GET /Claims?q=library&status=Pending
    public async Task<IActionResult> Index(string? q, ClaimStatus? status) => View(new ClaimsPage
    {
        Q = q, Status = status,
        Claims = await claims.SearchAsync(q, status, User.GetUserId())
    });

    // GET /Claims/Create?foundItemId=2
    public async Task<IActionResult> Create(int foundItemId)
    {
        var form = new ClaimForm
        {
            FoundItemId = foundItemId,
            LostItemId = HttpContext.Session.GetInt32("LastLostReportId")
        };
        return await ShowFormAsync(form) ? View(form) : NotFound();
    }

    [HttpPost]
    public async Task<IActionResult> Create(ClaimForm form)
    {
        if (ModelState.IsValid)
        {
            var result = await claims.AddAsync(form, User.GetUserId());
            if (result.Succeeded)
            {
                TempData["Success"] = "Claim submitted. An administrator will check your answer.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError("", result.Message);
        }
        return await ShowFormAsync(form) ? View(form) : NotFound();
    }

    public async Task<IActionResult> Edit(int id)
    {
        var claim = await claims.GetOwnAsync(id, User.GetUserId());
        if (claim is null) return NotFound();
        if (claim.Status != ClaimStatus.Pending)
        {
            TempData["Error"] = "This claim is no longer pending.";
            return RedirectToAction(nameof(Index));
        }
        var form = ClaimForm.From(claim);
        return await ShowFormAsync(form) ? View(form) : NotFound();
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, ClaimForm form)
    {
        if (ModelState.IsValid)
        {
            var result = await claims.UpdateAsync(id, form, User.GetUserId());
            return this.Finish(result, "Claim updated.", RedirectToAction(nameof(Index)));
        }
        return await ShowFormAsync(form) ? View(form) : NotFound();
    }

    // Confirmation page
    public async Task<IActionResult> Delete(int id)
    {
        var claim = await claims.GetOwnAsync(id, User.GetUserId());
        return claim is null ? NotFound() : View(claim);
    }

    [HttpPost, ActionName(nameof(Delete))]
    public async Task<IActionResult> DeleteConfirmed(int id) => this.Finish(
        await claims.WithdrawAsync(id, User.GetUserId()),
        "Your pending claim was withdrawn.", RedirectToAction(nameof(Index)));

    // Loads the found item and the user's own lost reports that the claim form displays.
    private async Task<bool> ShowFormAsync(ClaimForm form)
    {
        ViewBag.FoundItem = await reports.GetFoundAsync(form.FoundItemId);
        ViewBag.LostReports = new SelectList(
            (await claims.LinkableReportsAsync(User.GetUserId())).Select(l => new { l.Id, Text = $"#{l.Id} {l.Summary()}" }),
            "Id", "Text");
        return ViewBag.FoundItem is not null;
    }
}
