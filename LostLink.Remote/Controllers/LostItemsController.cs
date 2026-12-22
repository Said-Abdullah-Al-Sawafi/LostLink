using LostLink.Remote.Models;
using LostLink.Remote.Services;
using Microsoft.AspNetCore.Mvc;

namespace LostLink.Remote.Controllers;

public class LostItemsController(LostLinkApi api) : RemoteController(api)
{
    private const string Path = "lostitems";

    // GET api/lostitems?q=...
    public async Task<IActionResult> Index(ReportSearch search)
    {
        var result = await Api.SearchReportsAsync<LostItem>(Path, search);
        return result.Succeeded ? View(new ReportListPage<LostItem>(search, result.Value!)) : Failed(result);
    }

    // GET api/lostitems/{id} and GET api/lostitems/{id}/matches
    public async Task<IActionResult> Details(int id)
    {
        var item = await Api.GetAsync<LostItem>(Path, id);
        if (!item.Succeeded) return Failed(item);
        var matches = await Api.MatchesAsync(Path, id);
        return matches.Succeeded ? View(new ItemPage<LostItem>(item.Value!, matches.Value!)) : Failed(matches);
    }

    public IActionResult Create() =>
        Api.SignedIn ? View(new LostItemForm { DateLost = DateTime.Today }) : SignInAgain();

    // POST api/lostitems
    [HttpPost]
    public async Task<IActionResult> Create(LostItemForm form)
    {
        if (!ModelState.IsValid) return View(form);
        var result = await Api.AddAsync<LostItem>(Path, form);
        return result.Succeeded
            ? Finish(result, "Lost report added.", RedirectToAction(nameof(Details), new { id = result.Value!.Id }))
            : Redisplay(result, form);
    }

    public async Task<IActionResult> Edit(int id)
    {
        if (!Api.SignedIn) return SignInAgain();
        var result = await Api.GetAsync<LostItem>(Path, id);
        if (!result.Succeeded) return Failed(result);
        return result.Value!.IsOwner ? View(LostItemForm.From(result.Value)) : NotYours(id);
    }

    // PUT api/lostitems/{id}
    [HttpPost]
    public async Task<IActionResult> Edit(int id, LostItemForm form)
    {
        if (!ModelState.IsValid) return View(form);
        var result = await Api.UpdateAsync(Path, id, form);
        return result.Succeeded
            ? Finish(result, "Lost report updated.", RedirectToAction(nameof(Details), new { id }))
            : Redisplay(result, form);
    }

    public async Task<IActionResult> Delete(int id)
    {
        if (!Api.SignedIn) return SignInAgain();
        var result = await Api.GetAsync<LostItem>(Path, id);
        if (!result.Succeeded) return Failed(result);
        return result.Value!.IsOwner ? View(result.Value) : NotYours(id);
    }

    // DELETE api/lostitems/{id}
    [HttpPost, ActionName(nameof(Delete))]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await Api.DeleteAsync(Path, id);
        return Finish(result, "Lost report deleted.", result.Succeeded
            ? RedirectToAction(nameof(Index), new { mine = true })
            : RedirectToAction(nameof(Details), new { id }));
    }

    private RedirectToActionResult NotYours(int id)
    {
        TempData["Error"] = "That report belongs to another account.";
        return RedirectToAction(nameof(Details), new { id });
    }
}
