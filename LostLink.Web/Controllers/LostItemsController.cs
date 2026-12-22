using LostLink.Models;
using LostLink.Services;
using LostLink.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LostLink.Controllers;

// Members search, add, update and delete lost reports.
[Authorize]
[AutoValidateAntiforgeryToken]
public class LostItemsController(ReportService reports) : Controller
{
    // GET /LostItems?q=iphone&category=Electronics&status=Active&mine=true
    [AllowAnonymous]
    public async Task<IActionResult> Index(ReportSearch search) => View(new ReportListPage<LostItem>
    {
        Search = search,
        Items = await reports.SearchLostAsync(search, User.FindUserId())
    });

    [AllowAnonymous]
    public async Task<IActionResult> Details(int id)
    {
        var item = await reports.GetLostAsync(id);
        if (item is null) return NotFound();
        return View(new LostItemPage
        {
            Item = item,
            Matches = item.Status == ItemStatus.Active ? await reports.MatchesForAsync(item) : [],
            CanManage = CanManage(item)
        });
    }

    public IActionResult Create() => View(new LostItemForm { DateLost = DateTime.Today });

    [HttpPost]
    public async Task<IActionResult> Create(LostItemForm form)
    {
        if (!ModelState.IsValid) return View(form);
        var result = await reports.AddLostAsync(form, User.GetUserId());
        if (!result.Succeeded)
        {
            ModelState.AddModelError("", result.Message);
            return View(form);
        }
        HttpContext.Session.SetInt32("LastLostReportId", result.Id);
        TempData["Success"] = $"Lost report #{result.Id} registered. It is scored against every found item.";
        return RedirectToAction(nameof(Details), new { id = result.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var item = await reports.GetLostAsync(id);
        if (item is null) return NotFound();
        return CanManage(item) ? View(LostItemForm.From(item)) : StatusCode(StatusCodes.Status403Forbidden);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, LostItemForm form)
    {
        if (!ModelState.IsValid) return View(form);
        var result = await reports.UpdateLostAsync(id, form, User.GetUserId(), User.IsAdmin());
        return this.Finish(result, "Lost report updated.", RedirectToAction(nameof(Details), new { id }));
    }

    // Confirmation page
    public async Task<IActionResult> Delete(int id)
    {
        var item = await reports.GetLostAsync(id);
        if (item is null) return NotFound();
        return CanManage(item) ? View(item) : StatusCode(StatusCodes.Status403Forbidden);
    }

    [HttpPost, ActionName(nameof(Delete))]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await reports.DeleteLostAsync(id, User.GetUserId(), User.IsAdmin());
        if (result.Succeeded && HttpContext.Session.GetInt32("LastLostReportId") == id)
            HttpContext.Session.Remove("LastLostReportId");
        return this.Finish(result, "Lost report deleted.", result.Succeeded
            ? RedirectToAction(nameof(Index), new { mine = true })
            : RedirectToAction(nameof(Details), new { id }));
    }

    private bool CanManage(LostItem item) => User.IsAdmin() || item.UserId == User.FindUserId();
}
