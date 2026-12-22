using LostLink.Models;
using LostLink.Services;
using LostLink.ViewModels;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LostLink.Controllers.Api;

// Lost reports for remote clients. Mirrors LostItemsController.
[ApiController]
[Route("api/lostitems")]
[Authorize(AuthenticationSchemes = BearerTokenDefaults.AuthenticationScheme)]
public class LostItemsApiController(ReportService reports) : ControllerBase
{
    // GET api/lostitems?q=library&category=Electronics&status=Active&mine=true
    [HttpGet, AllowAnonymous]
    public async Task<ActionResult<IEnumerable<LostItemDto>>> Search([FromQuery] ReportSearch search)
    {
        var userId = User.FindUserId();
        var items = await reports.SearchLostAsync(search, userId);
        return Ok(items.Select(item => LostItemDto.From(item, userId)));
    }

    // GET api/lostitems/1
    [HttpGet("{id:int}"), AllowAnonymous]
    public async Task<ActionResult<LostItemDto>> Get(int id)
    {
        var item = await reports.GetLostAsync(id);
        return item is null ? this.ToProblem(Result.NotFound) : LostItemDto.From(item, User.FindUserId());
    }

    // GET api/lostitems/1/matches
    [HttpGet("{id:int}/matches"), AllowAnonymous]
    public async Task<ActionResult<IEnumerable<MatchDto>>> Matches(int id)
    {
        var item = await reports.GetLostAsync(id);
        if (item is null) return this.ToProblem(Result.NotFound);
        if (item.Status != ItemStatus.Active) return Ok(Array.Empty<MatchDto>());
        return Ok((await reports.MatchesForAsync(item))
            .Select(m => new MatchDto(m.Score, m.Level, m.Found.Id, m.Found.Summary(), m.Reasons)));
    }

    // POST api/lostitems
    [HttpPost]
    public async Task<ActionResult<LostItemDto>> Post(LostItemForm form)
    {
        var userId = User.GetUserId();
        var result = await reports.AddLostAsync(form, userId);
        if (!result.Succeeded) return this.ToProblem(result);
        var item = await reports.GetLostAsync(result.Id);
        return CreatedAtAction(nameof(Get), new { id = result.Id }, LostItemDto.From(item!, userId));
    }

    // PUT api/lostitems/1
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Put(int id, LostItemForm form)
    {
        var result = await reports.UpdateLostAsync(id, form, User.GetUserId(), isAdmin: false);
        return result.Succeeded ? NoContent() : this.ToProblem(result);
    }

    // DELETE api/lostitems/1
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await reports.DeleteLostAsync(id, User.GetUserId(), isAdmin: false);
        return result.Succeeded ? NoContent() : this.ToProblem(result);
    }
}
