using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using LostLink.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace LostLink.Pages;

public class LoginModel(LostLinkStore store, IPasswordHasher<string> hasher, ILogger<LoginModel> logger) : PageModel
{
    [BindProperty, Required, StringLength(40)] public string Username { get; set; } = "";
    [BindProperty, Required, DataType(DataType.Password), StringLength(128)] public string Password { get; set; } = "";
    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }
    [BindProperty] public bool RememberMe { get; set; }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        try
        {
            var account = store.FindAccount(Username.Trim());
            if (account is null || account.PasswordHash.Length == 0 ||
                hasher.VerifyHashedPassword(account.Username, account.PasswordHash, Password) == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError("", "The username or password is incorrect.");
                return Page();
            }

            HttpContext.Session.Clear();
            var identity = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, account.Id.ToString()),
                new Claim(ClaimTypes.Name, account.Username),
                new Claim(ClaimTypes.Role, account.IsAdmin ? "Admin" : "Member")
            }, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(new ClaimsPrincipal(identity),
                new AuthenticationProperties { IsPersistent = RememberMe });
            TempData["Success"] = "Signed in.";
            return Url.IsLocalUrl(ReturnUrl) ? LocalRedirect(ReturnUrl!) : RedirectToPage("/Index");
        }
        catch (SqlException ex)
        {
            logger.LogError(ex, "Sign-in database lookup failed");
            ModelState.AddModelError("", "Sign-in is temporarily unavailable. Please try again.");
            return Page();
        }
    }

    public async Task<IActionResult> OnPostLogoutAsync()
    {
        HttpContext.Session.Clear();
        await HttpContext.SignOutAsync();
        return RedirectToPage("/Index");
    }
}
