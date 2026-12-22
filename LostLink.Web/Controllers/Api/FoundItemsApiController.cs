using LostLink.Models;
using LostLink.Services;
using LostLink.ViewModels;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LostLink.Controllers.Api;

// Found reports for remote clients. Mirrors FoundItemsController.
[ApiController]
[Route("api/founditems")]
[Authorize(AuthenticationSchemes = BearerTokenDefaults.AuthenticationScheme)]
public class FoundItemsApiController(ReportService reports, ClaimService claims) : ControllerBase
{
    // GET api/founditems?q=library&category=Electronics&status=Active&mine=true
    [HttpGet, AllowAnonymous]
    public async Task<ActionResult<IEnumerable<FoundItemDto>>> Search([FromQuery] ReportSearch search)
    {
        var userId = User.FindUserId();
        var items = await reports.SearchFoundAsync(search, userId);
        return Ok(items.Select(item => FoundItemDto.From(item, userId)));
    }

    // GET api/founditems/1
    [HttpGet("{id:int}"), AllowAnonymous]
    public async Task<ActionResult<FoundItemDto>> Get(int id)
    {
        var item = await reports.GetFoundAsync(id);
        if (item is null) return this.ToProblem(Result.NotFound);
        var userId = User.FindUserId();
        return FoundItemDto.From(item, userId, await claims.ApprovedForAsync(id, userId, isAdmin: false));
    }

    // GET api/founditems/1/matches
    [HttpGet("{id:int}/matches"), AllowAnonymous]
    public async Task<ActionResult<IEnumerable<MatchDto>>> Matches(int id)
    {
        var item = await reports.GetFoundAsync(id);
        if (item is null) return this.ToProblem(Result.NotFound);
        if (item.Status != ItemStatus.Active) return Ok(Array.Empty<MatchDto>());
        return Ok((await reports.MatchesForAsync(item))
            .Select(m => new MatchDto(m.Score, m.Level, m.Lost.Id, m.Lost.Summary(), m.Reasons)));
    }

    // POST api/founditems
    [HttpPost]
    public async Task<ActionResult<FoundItemDto>> Post(FoundItemForm form)
    {
        var userId = User.GetUserId();
        var result = await reports.AddFoundAsync(form, userId);
        if (!result.Succeeded) return this.ToProblem(result);
        var item = await reports.GetFoundAsync(result.Id);
        return CreatedAtAction(nameof(Get), new { id = result.Id }, FoundItemDto.From(item!, userId));
    }

    // PUT api/founditems/1
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Put(int id, FoundItemForm form)
    {
        var result = await reports.UpdateFoundAsync(id, form, User.GetUserId(), isAdmin: false);
        return result.Succeeded ? NoContent() : this.ToProblem(result);
    }

    // DELETE api/founditems/1
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await reports.DeleteFoundAsync(id, User.GetUserId(), isAdmin: false);
        return result.Succeeded ? NoContent() : this.ToProblem(result);
    }
}
