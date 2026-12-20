using System.Diagnostics;
using FarmSpect.Models;
using FarmSpect.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace FarmSpect.Controllers;

public class HomeController : Controller
{
    private readonly AnalyticsService _analyticsService;
    private readonly LocalizationService _loc;
    private readonly UserManager<ApplicationUser> _userManager;

    public HomeController(
        AnalyticsService analyticsService,
        LocalizationService loc,
        UserManager<ApplicationUser> userManager)
    {
        _analyticsService = analyticsService;
        _loc = loc;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        int? cropId = null,
        string? tab = null,
        string? region = null,
        string? city = null,
        decimal? offer = null)
    {
        var currentUser = User.Identity?.IsAuthenticated == true
            ? await _userManager.GetUserAsync(User)
            : null;

        var viewModel = await _analyticsService.BuildDashboardAsync(
            cropId, tab, region, city, offer, currentUser, _loc.IsTagalog);

        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> EvaluateOffer(
        int cropId,
        string? tab = null,
        string? region = null,
        string? city = null,
        decimal offer = 0)
    {
        var currentUser = User.Identity?.IsAuthenticated == true
            ? await _userManager.GetUserAsync(User)
            : null;

        var dashboard = await _analyticsService.BuildDashboardAsync(
            cropId, tab, region, city, offer, currentUser, _loc.IsTagalog);

        var eval = AnalyticsService.EvaluateOffer(offer, dashboard.OfferBenchmark);
        return Json(new
        {
            isValid = eval.IsValid,
            errorMessage = eval.IsValid
                ? null
                : (offer <= 0 ? _loc.T("Offer_Invalid") : _loc.T("Offer_NoBenchmark")),
            offerPrice = eval.OfferPrice,
            verdictCode = eval.VerdictCode,
            diffFromAvgPeso = eval.DiffFromAvgPeso,
            diffFromAvgPercent = eval.DiffFromAvgPercent,
            recommendedFairFloor = eval.RecommendedFairFloor,
            benchmarkLabel = dashboard.OfferBenchmarkLabel,
            benchmarkMin = eval.BenchmarkMin,
            benchmarkAvg = eval.BenchmarkAvg,
            benchmarkMax = eval.BenchmarkMax,
            benchmarkLogCount = dashboard.OfferBenchmark.LogCount,
            evaluatedAtIso = DateTime.UtcNow.ToString("O")
        });
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
