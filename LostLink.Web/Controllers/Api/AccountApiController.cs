using LostLink.Services;
using LostLink.ViewModels;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LostLink.Controllers.Api;

// POST api/account/register and POST api/account/login
[ApiController]
[Route("api/account")]
public class AccountApiController(AccountService accounts) : ControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterForm form)
    {
        var result = await accounts.AddAsync(form);
        return result.Succeeded ? StatusCode(StatusCodes.Status201Created) : this.ToProblem(result);
    }

    // Returns { accessToken, expiresIn, ... }. Clients send it as "Authorization: Bearer <token>".
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginForm form)
    {
        var user = await accounts.CheckPasswordAsync(form.Username, form.Password);
        if (user is null)
            return Problem(detail: "The username or password is incorrect.", statusCode: StatusCodes.Status401Unauthorized);

        // The API is for normal users, so even an administrator gets a member token here.
        const string scheme = BearerTokenDefaults.AuthenticationScheme;
        return SignIn(user.ToPrincipal(scheme, isAdmin: false), scheme);
    }
}
