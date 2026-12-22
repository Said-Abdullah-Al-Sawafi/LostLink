using LostLink.Models;
using LostLink.Services;
using LostLink.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LostLink.Controllers;

// Administrators decide claims and search, add, update and delete user accounts.
[Authorize(Roles = "Admin")]
[AutoValidateAntiforgeryToken]
public class AdminController(ClaimService claims, AccountService accounts) : Controller
{
    // ---------- claims desk ----------

    // GET /Admin?q=salim&status=Pending. The desk opens on pending claims.
    public async Task<IActionResult> Index(string? q, ClaimStatus? status)
    {
        if (!Request.Query.ContainsKey("status")) status = ClaimStatus.Pending;
        return View(new ClaimsPage { Q = q, Status = status, Claims = await claims.SearchAsync(q, status, userId: null) });
    }

    [HttpPost]
    public async Task<IActionResult> Decide(int id, bool approve) => this.Finish(
        await claims.DecideAsync(id, approve),
        approve ? "Claim approved." : "Claim rejected.", RedirectToAction(nameof(Index)));

    // ---------- users ----------

    // GET /Admin/Users?q=campus
    public async Task<IActionResult> Users(string? q) =>
        View(new UsersPage { Q = q, Users = await accounts.SearchAsync(q) });

    public IActionResult CreateUser() => View(new CreateUserForm());

    [HttpPost]
    public async Task<IActionResult> CreateUser(CreateUserForm form)
    {
        if (!ModelState.IsValid) return View(form);
        var result = await accounts.AddAsync(form, form.IsAdmin);
        if (!result.Succeeded)
        {
            ModelState.AddModelError("", result.Message);
            return View(form);
        }
        TempData["Success"] = $"Account {form.Username} created.";
        return RedirectToAction(nameof(Users));
    }

    public async Task<IActionResult> EditUser(int id)
    {
        var user = await accounts.GetAsync(id);
        return user is null ? NotFound() : View(new EditUserForm
        {
            Id = user.Id, Username = user.Username, Email = user.Email, Phone = user.Phone, IsAdmin = user.IsAdmin
        });
    }

    [HttpPost]
    public async Task<IActionResult> EditUser(EditUserForm form)
    {
        if (!ModelState.IsValid) return View(form);
        var result = await accounts.UpdateAsync(form, User.GetUserId());
        if (result.Outcome != Outcome.Conflict)
            return this.Finish(result, "Account updated.", RedirectToAction(nameof(Users)));
        ModelState.AddModelError("", result.Message);
        return View(form);
    }

    // Confirmation page
    public async Task<IActionResult> DeleteUser(int id)
    {
        var user = await accounts.GetAsync(id);
        return user is null ? NotFound() : View(user);
    }

    [HttpPost, ActionName(nameof(DeleteUser))]
    public async Task<IActionResult> DeleteUserConfirmed(int id) => this.Finish(
        await accounts.DeleteAsync(id, User.GetUserId()), "Account deleted.", RedirectToAction(nameof(Users)));
}
