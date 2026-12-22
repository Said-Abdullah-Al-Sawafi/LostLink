using LostLink.Remote.Models;
using LostLink.Remote.Services;
using Microsoft.AspNetCore.Mvc;

namespace LostLink.Remote.Controllers;

public class AccountController(LostLinkApi api) : RemoteController(api)
{
    public IActionResult Login(string? returnUrl) => View(new LoginForm { ReturnUrl = returnUrl });

    [HttpPost]
    public async Task<IActionResult> Login(LoginForm form)
    {
        if (!ModelState.IsValid) return View(form);
        Api.SignOut();
        var result = await Api.LoginAsync(form);
        if (!result.Succeeded) return Redisplay(result, form);
        TempData["Success"] = "Signed in through the Web API.";
        return Url.IsLocalUrl(form.ReturnUrl) ? LocalRedirect(form.ReturnUrl) : RedirectToAction("Index", "Home");
    }

    public IActionResult Register() => View(new RegisterForm());

    [HttpPost]
    public async Task<IActionResult> Register(RegisterForm form)
    {
        if (!ModelState.IsValid) return View(form);
        var result = await Api.RegisterAsync(form);
        return result.Succeeded
            ? Finish(result, "Account created. You can now sign in.", RedirectToAction(nameof(Login)))
            : Redisplay(result, form);
    }

    [HttpPost]
    public IActionResult Logout()
    {
        Api.SignOut();
        return RedirectToAction("Index", "Home");
    }
}
