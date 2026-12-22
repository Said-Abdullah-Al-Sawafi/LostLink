using System.Net;
using LostLink.Remote.Services;
using Microsoft.AspNetCore.Mvc;

namespace LostLink.Remote.Controllers;

// Turns failed Web API answers into pages. Shared by all controllers that call the API.
[AutoValidateAntiforgeryToken]
public abstract class RemoteController(LostLinkApi api) : Controller
{
    protected LostLinkApi Api { get; } = api;

    // For pages without a form: sign in on 401, otherwise an error page with the API's message.
    protected IActionResult Failed<T>(ApiResult<T> result)
    {
        if (result.Status == HttpStatusCode.Unauthorized) return SignInAgain();
        Response.StatusCode = (int)(result.Status ?? HttpStatusCode.BadGateway);
        return View("ApiError", result.Error);
    }

    // For forms: show the API's messages beside the fields and keep what the user typed.
    protected IActionResult Redisplay<T>(ApiResult<T> result, object form)
    {
        if (result.Status == HttpStatusCode.Unauthorized && Api.SignedIn) return SignInAgain();
        foreach (var (field, messages) in result.FieldErrors)
            foreach (var message in messages)
                ModelState.AddModelError(field, message);
        if (result.FieldErrors.Count == 0) ModelState.AddModelError("", result.Error);
        return View(form);
    }

    // For POST actions that return to another page.
    protected IActionResult Finish<T>(ApiResult<T> result, string success, IActionResult next)
    {
        if (result.Status == HttpStatusCode.Unauthorized) return SignInAgain();
        TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded ? success : result.Error;
        return next;
    }

    protected IActionResult SignInAgain()
    {
        Api.SignOut();
        TempData["Error"] = "Sign in to continue.";
        var returnUrl = HttpMethods.IsGet(Request.Method) ? Request.Path + Request.QueryString : null;
        return RedirectToAction("Login", "Account", new { returnUrl });
    }
}
