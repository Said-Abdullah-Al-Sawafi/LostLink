using LostLink.Models;
using LostLink.Services;
using LostLink.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LostLink.Controllers;

// Members search, add, update and delete found reports.
[Authorize]
[AutoValidateAntiforgeryToken]
public class FoundItemsController(ReportService reports, ClaimService claims) : Controller
{
    // GET /FoundItems?q=wallet&category=Wallets&status=Active&mine=true
    [AllowAnonymous]
    public async Task<IActionResult> Index(ReportSearch search) => View(new ReportListPage<FoundItem>
    {
        Search = search,
        Items = await reports.SearchFoundAsync(search, User.FindUserId())
    });

    [AllowAnonymous]
    public async Task<IActionResult> Details(int id)
    {
        var item = await reports.GetFoundAsync(id);
        if (item is null) return NotFound();
        return View(new FoundItemPage
        {
            Item = item,
            Matches = item.Status == ItemStatus.Active ? await reports.MatchesForAsync(item) : [],
            ApprovedClaim = await claims.ApprovedForAsync(id, User.FindUserId(), User.IsAdmin()),
            IsOwner = item.UserId == User.FindUserId(),
            CanManage = CanManage(item)
        });
    }

    public IActionResult Create() => View(new FoundItemForm { DateFound = DateTime.Today });

    [HttpPost]
    public async Task<IActionResult> Create(FoundItemForm form)
    {
        if (!ModelState.IsValid) return View(form);
        var result = await reports.AddFoundAsync(form, User.GetUserId());
        if (!result.Succeeded)
        {
            ModelState.AddModelError("", result.Message);
            return View(form);
        }
        TempData["Success"] = $"Found report #{result.Id} registered. Anyone who claims it must answer your secret question.";
        return RedirectToAction(nameof(Details), new { id = result.Id });
    }

    // AJAX: the live match preview beside the form
    public async Task<IActionResult> Preview(ItemCategory? category, string? colour, string? brand,
        string? location, DateTime? dateFound, string? description)
    {
        var matches = await reports.MatchesForAsync(new FoundItem
        {
            Category = category ?? ItemCategory.Other,
            Colour = colour ?? "",
            Brand = brand,
            Location = location ?? "",
            DateFound = dateFound ?? DateTime.Today,
            Description = description ?? ""
        });
        return Json(matches.Take(3).Select(m => new
        {
            score = m.Score, level = m.Level, reasons = m.Reasons, lostSummary = m.Lost.Summary()
        }));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var item = await reports.GetFoundAsync(id);
        if (item is null) return NotFound();
        return CanManage(item) ? View(FoundItemForm.From(item)) : StatusCode(StatusCodes.Status403Forbidden);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, FoundItemForm form)
    {
        if (!ModelState.IsValid) return View(form);
        var result = await reports.UpdateFoundAsync(id, form, User.GetUserId(), User.IsAdmin());
        return this.Finish(result, "Found report updated.", RedirectToAction(nameof(Details), new { id }));
    }

    // Confirmation page
    public async Task<IActionResult> Delete(int id)
    {
        var item = await reports.GetFoundAsync(id);
        if (item is null) return NotFound();
        return CanManage(item) ? View(item) : StatusCode(StatusCodes.Status403Forbidden);
    }

    [HttpPost, ActionName(nameof(Delete))]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await reports.DeleteFoundAsync(id, User.GetUserId(), User.IsAdmin());
        return this.Finish(result, "Found report deleted.", result.Succeeded
            ? RedirectToAction(nameof(Index), new { mine = true })
            : RedirectToAction(nameof(Details), new { id }));
    }

    private bool CanManage(FoundItem item) => User.IsAdmin() || item.UserId == User.FindUserId();
}
