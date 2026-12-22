using LostLink.Services;
using LostLink.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace LostLink.Controllers;

[AutoValidateAntiforgeryToken]
public class AccountController(AccountService accounts) : Controller
{
    public IActionResult Login(string? returnUrl) => View(new LoginForm { ReturnUrl = returnUrl });

    [HttpPost]
    public async Task<IActionResult> Login(LoginForm form)
    {
        if (!ModelState.IsValid) return View(form);
        var user = await accounts.CheckPasswordAsync(form.Username, form.Password);
        if (user is null)
        {
            ModelState.AddModelError("", "The username or password is incorrect.");
            return View(form);
        }

        HttpContext.Session.Clear();
        const string scheme = CookieAuthenticationDefaults.AuthenticationScheme;
        await HttpContext.SignInAsync(scheme, user.ToPrincipal(scheme, user.IsAdmin),
            new AuthenticationProperties { IsPersistent = form.RememberMe });
        TempData["Success"] = "Signed in.";
        return Url.IsLocalUrl(form.ReturnUrl) ? LocalRedirect(form.ReturnUrl) : RedirectToAction("Index", "Home");
    }

    public IActionResult Register() => View(new RegisterForm());

    [HttpPost]
    public async Task<IActionResult> Register(RegisterForm form)
    {
        if (!ModelState.IsValid) return View(form);
        var result = await accounts.AddAsync(form);
        if (!result.Succeeded)
        {
            ModelState.AddModelError("", result.Message);
            return View(form);
        }
        TempData["Success"] = "Account created. You can now sign in.";
        return RedirectToAction(nameof(Login));
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        HttpContext.Session.Clear();
        await HttpContext.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }
}
