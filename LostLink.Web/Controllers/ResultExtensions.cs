using LostLink.Services;
using Microsoft.AspNetCore.Mvc;

namespace LostLink.Controllers;

public static class ResultExtensions
{
    // Finishes a page action that has no form to redisplay: a message, or the 404/403 page.
    public static IActionResult Finish(this Controller controller, Result result, string success, IActionResult next)
    {
        if (result.Outcome == Outcome.NotFound) return controller.NotFound();
        if (result.Outcome == Outcome.Forbidden) return controller.StatusCode(StatusCodes.Status403Forbidden);
        controller.TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded ? success : result.Message;
        return next;
    }

    // Web API version: 404, 403 or 409 with a JSON problem body.
    public static ObjectResult ToProblem(this ControllerBase controller, Result result) =>
        controller.Problem(detail: result.Message, statusCode: result.Outcome switch
        {
            Outcome.NotFound => StatusCodes.Status404NotFound,
            Outcome.Forbidden => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status409Conflict
        });
}
