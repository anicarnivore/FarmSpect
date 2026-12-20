using FarmSpect.Data;
using FarmSpect.Models;
using FarmSpect.Services;
using FarmSpect.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace FarmSpect.Controllers;

public class PriceLogsController : Controller
{
    private readonly PriceLogService _priceLogService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly LocalizationService _loc;

    public PriceLogsController(
        PriceLogService priceLogService,
        UserManager<ApplicationUser> userManager,
        LocalizationService loc)
    {
        _priceLogService = priceLogService;
        _userManager = userManager;
        _loc = loc;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string? region, string lang = "EN")
    {
        var viewModel = await _priceLogService.GetPriceBoardAsync(region, lang);
        return View(viewModel);
    }

    [HttpGet]
    [Authorize(Roles = "Producer,Admin")]
    public async Task<IActionResult> Create()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        ViewBag.CanLog = User.IsInRole("Admin") || user.VerificationStatus == "Verified";
        ViewBag.VerificationStatus = user.VerificationStatus;

        var defaultRegion = PhilippineLocations.RegionsAndCities.ContainsKey(user.Region)
            ? user.Region
            : "CAR";
        var defaultCity = PhilippineLocations.RegionsAndCities[defaultRegion].Contains(user.City)
            ? user.City
            : PhilippineLocations.RegionsAndCities[defaultRegion].First();

        var vm = new CreatePriceLogViewModel
        {
            Region = defaultRegion,
            City = defaultCity,
            Crops = await _priceLogService.GetCropOptionsAsync(),
            AvailableRegions = PhilippineLocations.Regions.ToList(),
            CitiesByRegion = PhilippineLocations.RegionsAndCities
                .ToDictionary(k => k.Key, v => v.Value.ToList())
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Producer,Admin")]
    public async Task<IActionResult> Create(CreatePriceLogViewModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var canLog = User.IsInRole("Admin") || user.VerificationStatus == "Verified";
        ViewBag.CanLog = canLog;
        ViewBag.VerificationStatus = user.VerificationStatus;

        if (!canLog)
        {
            TempData["Error"] = user.VerificationStatus == "Rejected"
                ? _loc.T("Log_RejectedWarning")
                : _loc.T("Log_PendingWarning");
            return RedirectToAction(nameof(Create));
        }

        if (!ModelState.IsValid)
        {
            model.Crops = await _priceLogService.GetCropOptionsAsync();
            model.AvailableRegions = PhilippineLocations.Regions.ToList();
            model.CitiesByRegion = PhilippineLocations.RegionsAndCities
                .ToDictionary(k => k.Key, v => v.Value.ToList());
            return View(model);
        }

        var (success, isFlagged, errorMessage) = await _priceLogService.CreatePriceLogAsync(model, user.Id);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, errorMessage ?? "Unable to save price log.");
            model.Crops = await _priceLogService.GetCropOptionsAsync();
            model.AvailableRegions = PhilippineLocations.Regions.ToList();
            model.CitiesByRegion = PhilippineLocations.RegionsAndCities
                .ToDictionary(k => k.Key, v => v.Value.ToList());
            return View(model);
        }

        if (isFlagged)
        {
            TempData["Warning"] = _loc.T("Log_FlaggedWarning");
        }
        else
        {
            TempData["Success"] = _loc.T("Log_Success");
        }

        return RedirectToAction("Index", "Home", new { cropId = model.CropId, tab = "region", region = model.Region });
    }

    // ===== My Logs + Edit/Delete (24h Window) =====

    [HttpGet]
    [Authorize(Roles = "Producer,Admin")]
    public async Task<IActionResult> MyLogs()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var logs = await _priceLogService.GetMyLogsAsync(user.Id, User.IsInRole("Admin"));
        return View(logs);
    }

    [HttpGet]
    [Authorize(Roles = "Producer,Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var (model, error) = await _priceLogService.GetLogForEditAsync(id, user.Id, User.IsInRole("Admin"));
        if (model == null)
        {
            TempData["Error"] = error == "WINDOW_EXPIRED" ? _loc.T("Log_WindowExpired") : error;
            return RedirectToAction(nameof(MyLogs));
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Producer,Admin")]
    public async Task<IActionResult> Edit(EditPriceLogViewModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        if (!User.IsInRole("Admin") && user.VerificationStatus != "Verified")
        {
            TempData["Error"] = user.VerificationStatus == "Rejected"
                ? _loc.T("Log_RejectedWarning")
                : _loc.T("Log_PendingWarning");
            return RedirectToAction(nameof(MyLogs));
        }

        if (!ModelState.IsValid)
        {
            model.Crops = await _priceLogService.GetCropOptionsAsync();
            model.AvailableRegions = PhilippineLocations.Regions.ToList();
            model.CitiesByRegion = PhilippineLocations.RegionsAndCities
                .ToDictionary(k => k.Key, v => v.Value.ToList());
            return View(model);
        }

        var (success, isFlagged, error) = await _priceLogService.UpdatePriceLogAsync(
            model, user.Id, User.IsInRole("Admin"));

        if (!success)
        {
            TempData["Error"] = error == "WINDOW_EXPIRED" ? _loc.T("Log_WindowExpired") : error;
            return RedirectToAction(nameof(MyLogs));
        }

        if (isFlagged)
            TempData["Warning"] = _loc.T("Log_UpdateFlagged");
        else
            TempData["Success"] = _loc.T("Log_UpdateSuccess");

        return RedirectToAction(nameof(MyLogs));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Producer,Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var (success, error) = await _priceLogService.DeletePriceLogAsync(id, user.Id, User.IsInRole("Admin"));
        if (!success)
        {
            TempData["Error"] = error == "WINDOW_EXPIRED" ? _loc.T("Log_WindowExpired") : error;
        }
        else
        {
            TempData["Success"] = _loc.T("Log_DeleteSuccess");
        }

        return RedirectToAction(nameof(MyLogs));
    }
}