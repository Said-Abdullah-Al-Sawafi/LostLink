using LostLink.Models;
using LostLink.Services;
using LostLink.ViewModels;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LostLink.Controllers.Api;

// The signed-in member's own claims, for remote clients. Mirrors ClaimsController.
[ApiController]
[Route("api/claims")]
[Authorize(AuthenticationSchemes = BearerTokenDefaults.AuthenticationScheme)]
public class ClaimsApiController(ClaimService claims) : ControllerBase
{
    // GET api/claims?q=library&status=Pending
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ClaimDto>>> Search(string? q, ClaimStatus? status) =>
        Ok((await claims.SearchAsync(q, status, User.GetUserId())).Select(ClaimDto.From));

    // GET api/claims/1
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ClaimDto>> Get(int id)
    {
        var claim = await claims.GetOwnAsync(id, User.GetUserId());
        return claim is null ? this.ToProblem(Result.NotFound) : ClaimDto.From(claim);
    }

    // POST api/claims
    [HttpPost]
    public async Task<ActionResult<ClaimDto>> Post(ClaimForm form)
    {
        var userId = User.GetUserId();
        var result = await claims.AddAsync(form, userId);
        if (!result.Succeeded) return this.ToProblem(result);
        var claim = await claims.GetOwnAsync(result.Id, userId);
        return CreatedAtAction(nameof(Get), new { id = result.Id }, ClaimDto.From(claim!));
    }

    // PUT api/claims/1
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Put(int id, ClaimForm form)
    {
        var result = await claims.UpdateAsync(id, form, User.GetUserId());
        return result.Succeeded ? NoContent() : this.ToProblem(result);
    }

    // DELETE api/claims/1
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await claims.WithdrawAsync(id, User.GetUserId());
        return result.Succeeded ? NoContent() : this.ToProblem(result);
    }
}
