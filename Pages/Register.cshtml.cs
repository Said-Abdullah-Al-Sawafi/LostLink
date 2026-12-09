using System.ComponentModel.DataAnnotations;
using LostLink.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace LostLink.Pages;

public class RegisterModel(LostLinkStore store, IPasswordHasher<string> hasher, ILogger<RegisterModel> logger) : PageModel
{
    [BindProperty, Required, RegularExpression(@"[a-zA-Z0-9_-]{3,40}",
        ErrorMessage = "Use 3 to 40 letters, digits, underscores or hyphens.")] public string Username { get; set; } = "";
    [BindProperty, Required, EmailAddress, StringLength(100)] public string Email { get; set; } = "";
    [BindProperty, Required, Phone, StringLength(25)] public string Phone { get; set; } = "";
    [BindProperty, Required, DataType(DataType.Password), StringLength(128, MinimumLength = 10)]
    public string Password { get; set; } = "";

    public IActionResult OnPost()
    {
        if (!ModelState.IsValid) return Page();
        try
        {
            store.Register(Username, hasher.HashPassword(Username, Password), Email, Phone);
            TempData["Success"] = "Account created. You can now sign in.";
            return RedirectToPage("/Login");
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            ModelState.AddModelError("", "That username or email is already registered.");
        }
        catch (SqlException ex)
        {
            logger.LogError(ex, "Account creation failed");
            ModelState.AddModelError("", "Could not create the account. Please try again.");
        }
        return Page();
    }
}
