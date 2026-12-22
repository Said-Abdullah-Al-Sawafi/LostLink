using System.Security.Claims;
using LostLink.Models;

namespace LostLink.Services;

public static class UserExtensions
{
    public static int? FindUserId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public static int GetUserId(this ClaimsPrincipal user) =>
        user.FindUserId() ?? throw new InvalidOperationException("This action needs a signed-in user.");

    public static bool IsAdmin(this ClaimsPrincipal user) => user.IsInRole("Admin");

    public static ClaimsPrincipal ToPrincipal(this AppUser user, string scheme, bool isAdmin) =>
        new(new ClaimsIdentity(
        [
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.Username),
            new(ClaimTypes.Role, isAdmin ? "Admin" : "Member")
        ], scheme));
}
