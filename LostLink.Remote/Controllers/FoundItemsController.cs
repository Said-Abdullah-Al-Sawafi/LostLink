using LostLink.Remote.Models;
using LostLink.Remote.Services;
using Microsoft.AspNetCore.Mvc;

namespace LostLink.Remote.Controllers;

public class FoundItemsController(LostLinkApi api) : RemoteController(api)
{
    private const string Path = "founditems";

    // GET api/founditems?q=...
    public async Task<IActionResult> Index(ReportSearch search)
    {
        var result = await Api.SearchReportsAsync<FoundItem>(Path, search);
        return result.Succeeded ? View(new ReportListPage<FoundItem>(search, result.Value!)) : Failed(result);
    }

    // GET api/founditems/{id} and GET api/founditems/{id}/matches
    public async Task<IActionResult> Details(int id)
    {
        var item = await Api.GetAsync<FoundItem>(Path, id);
        if (!item.Succeeded) return Failed(item);
        var matches = await Api.MatchesAsync(Path, id);
        return matches.Succeeded ? View(new ItemPage<FoundItem>(item.Value!, matches.Value!)) : Failed(matches);
    }

    public IActionResult Create() =>
        Api.SignedIn ? View(new FoundItemForm { DateFound = DateTime.Today }) : SignInAgain();

    // POST api/founditems
    [HttpPost]
    public async Task<IActionResult> Create(FoundItemForm form)
    {
        if (!ModelState.IsValid) return View(form);
        var result = await Api.AddAsync<FoundItem>(Path, form);
        return result.Succeeded
            ? Finish(result, "Found report added.", RedirectToAction(nameof(Details), new { id = result.Value!.Id }))
            : Redisplay(result, form);
    }

    public async Task<IActionResult> Edit(int id)
    {
        if (!Api.SignedIn) return SignInAgain();
        var result = await Api.GetAsync<FoundItem>(Path, id);
        if (!result.Succeeded) return Failed(result);
        return result.Value!.IsOwner ? View(FoundItemForm.From(result.Value)) : NotYours(id);
    }

    // PUT api/founditems/{id}
    [HttpPost]
    public async Task<IActionResult> Edit(int id, FoundItemForm form)
    {
        if (!ModelState.IsValid) return View(form);
        var result = await Api.UpdateAsync(Path, id, form);
        return result.Succeeded
            ? Finish(result, "Found report updated.", RedirectToAction(nameof(Details), new { id }))
            : Redisplay(result, form);
    }

    public async Task<IActionResult> Delete(int id)
    {
        if (!Api.SignedIn) return SignInAgain();
        var result = await Api.GetAsync<FoundItem>(Path, id);
        if (!result.Succeeded) return Failed(result);
        return result.Value!.IsOwner ? View(result.Value) : NotYours(id);
    }

    // DELETE api/founditems/{id}
    [HttpPost, ActionName(nameof(Delete))]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var result = await Api.DeleteAsync(Path, id);
        return Finish(result, "Found report deleted.", result.Succeeded
            ? RedirectToAction(nameof(Index), new { mine = true })
            : RedirectToAction(nameof(Details), new { id }));
    }

    private RedirectToActionResult NotYours(int id)
    {
        TempData["Error"] = "That report belongs to another account.";
        return RedirectToAction(nameof(Details), new { id });
    }
}
