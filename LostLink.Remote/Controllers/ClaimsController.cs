using LostLink.Remote.Models;
using LostLink.Remote.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace LostLink.Remote.Controllers;

public class ClaimsController(LostLinkApi api) : RemoteController(api)
{
    private const string Path = "claims";

    // GET api/claims?q=...
    public async Task<IActionResult> Index(string? q, ClaimStatus? status)
    {
        var result = await Api.SearchClaimsAsync(q, status);
        return result.Succeeded ? View(new ClaimsPage(q, status, result.Value!)) : Failed(result);
    }

    public async Task<IActionResult> Create(int foundItemId) =>
        Api.SignedIn ? await ShowFormAsync(new ClaimForm { FoundItemId = foundItemId }) : SignInAgain();

    // POST api/claims
    [HttpPost]
    public async Task<IActionResult> Create(ClaimForm form)
    {
        if (!ModelState.IsValid) return await ShowFormAsync(form);
        var result = await Api.AddAsync<Claim>(Path, form);
        if (result.Succeeded)
            return Finish(result, "Claim submitted. An administrator will check your answer.", RedirectToAction(nameof(Index)));
        var page = Redisplay(result, form);
        return page is ViewResult ? await ShowFormAsync(form) : page;
    }

    public async Task<IActionResult> Edit(int id)
    {
        var result = await Api.GetAsync<Claim>(Path, id);
        return result.Succeeded ? await ShowFormAsync(ClaimForm.From(result.Value!)) : Failed(result);
    }

    // PUT api/claims/{id}
    [HttpPost]
    public async Task<IActionResult> Edit(int id, ClaimForm form)
    {
        if (!ModelState.IsValid) return await ShowFormAsync(form);
        var result = await Api.UpdateAsync(Path, id, form);
        if (result.Succeeded) return Finish(result, "Claim updated.", RedirectToAction(nameof(Index)));
        var page = Redisplay(result, form);
        return page is ViewResult ? await ShowFormAsync(form) : page;
    }

    public async Task<IActionResult> Delete(int id)
    {
        var result = await Api.GetAsync<Claim>(Path, id);
        return result.Succeeded ? View(result.Value) : Failed(result);
    }

    // DELETE api/claims/{id}
    [HttpPost, ActionName(nameof(Delete))]
    public async Task<IActionResult> DeleteConfirmed(int id) =>
        Finish(await Api.DeleteAsync(Path, id), "Your pending claim was withdrawn.", RedirectToAction(nameof(Index)));

    // The form shows the found item's question and a list of the member's own active lost reports.
    private async Task<IActionResult> ShowFormAsync(ClaimForm form)
    {
        var found = await Api.GetAsync<FoundItem>("founditems", form.FoundItemId);
        if (!found.Succeeded) return Failed(found);
        var lost = await Api.SearchReportsAsync<LostItem>("lostitems", new() { Mine = true, Status = ItemStatus.Active });
        if (!lost.Succeeded) return Failed(lost);
        ViewBag.FoundItem = found.Value;
        ViewBag.LostReports = new SelectList(
            lost.Value!.Select(l => new { l.Id, Text = $"#{l.Id} {l.Summary}" }), "Id", "Text");
        return View(form);
    }
}
