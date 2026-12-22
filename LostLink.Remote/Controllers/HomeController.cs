using LostLink.Remote.Services;
using Microsoft.AspNetCore.Mvc;

namespace LostLink.Remote.Controllers;

public class HomeController(LostLinkApi api) : Controller
{
    public IActionResult Index()
    {
        ViewBag.BaseUrl = api.BaseUrl;
        return View();
    }

    [IgnoreAntiforgeryToken]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error(int? code) => View("ApiError", code == 404
        ? "We could not find that page."
        : "Something went wrong. Please go back and try again.");
}
