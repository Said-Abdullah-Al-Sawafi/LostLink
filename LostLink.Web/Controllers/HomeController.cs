using LostLink.Data;
using LostLink.Models;
using LostLink.Services;
using LostLink.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace LostLink.Controllers;

// Pages anyone can open.
public class HomeController(ReportService reports, ApplicationState state) : Controller
{
    private const string CategoryCookie = "LostLink.Category";

    public async Task<IActionResult> Index() => View(new DashboardPage
    {
        Counts = await reports.CountsAsync(),
        LatestLost = await reports.LatestLostAsync(),
        LatestFound = await reports.LatestFoundAsync(),
        LastLostReportId = HttpContext.Session.GetInt32("LastLostReportId"),
        HomeVisits = state.RecordHomeVisit()
    });

    // GET /Home/Browse?q=library&kind=lost&category=Keys
    public async Task<IActionResult> Browse(string? q, string? kind, ItemCategory? category)
    {
        // The last category is remembered for 30 days and used until the form sends another one.
        if (Request.Query.ContainsKey("category"))
            Response.Cookies.Append(CategoryCookie, category?.ToString() ?? "",
                new CookieOptions { MaxAge = TimeSpan.FromDays(30), SameSite = SameSiteMode.Lax, Secure = Request.IsHttps });
        else if (Enum.TryParse<ItemCategory>(Request.Cookies[CategoryCookie], out var saved) && Enum.IsDefined(saved))
            category = saved;

        bool? isLost = kind switch { "lost" => true, "found" => false, _ => null };
        return View(new BrowsePage
        {
            Q = q, Kind = kind, Category = category,
            Rows = await reports.BrowseAsync(q, isLost, category)
        });
    }

    public async Task<IActionResult> MatchCentre() => View(await reports.AllMatchesAsync());

    [IgnoreAntiforgeryToken]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error(int? code)
    {
        ViewBag.Code = code ?? 500;
        ViewBag.Message = code switch
        {
            404 => "We could not find that page or item. It may have been removed.",
            403 => "You are not allowed to view this page.",
            400 => "That request was not valid. Please go back and try again.",
            _ => "Something went wrong on our side. Please go back and try again."
        };
        return View();
    }
}
