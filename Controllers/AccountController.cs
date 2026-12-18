using FarmSpect.Data;
using FarmSpect.Models;
using FarmSpect.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FarmSpect.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _env;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ApplicationDbContext context,
        IWebHostEnvironment env)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _context = context;
        _env = env;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var result = await _signInManager.PasswordSignInAsync(
            model.Email.Trim(), model.Password, model.RememberMe, lockoutOnFailure: false);

        if (result.Succeeded)
        {
            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            {
                return LocalRedirect(model.ReturnUrl);
            }

            return RedirectToAction("Index", "Home");
        }

        ModelState.AddModelError(string.Empty, "Invalid email or password.");
        return View(model);
    }

    [HttpGet]
    public IActionResult Register(string role = "Producer")
    {
        ViewBag.Regions = PhilippineLocations.Regions.ToList();
        ViewBag.CitiesByRegion = PhilippineLocations.RegionsAndCities;
        return View(new RegisterViewModel { Role = role == "Buyer" ? "Buyer" : "Producer" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        ViewBag.Regions = PhilippineLocations.Regions.ToList();
        ViewBag.CitiesByRegion = PhilippineLocations.RegionsAndCities;

        if (!ModelState.IsValid) return View(model);

        var normalizedMobile = model.MobileNumber.Trim();
        var mobileExists = await _context.Users.AnyAsync(u => u.MobileNumber == normalizedMobile);
        if (mobileExists)
        {
            ModelState.AddModelError(nameof(model.MobileNumber), "This mobile number is already registered.");
            return View(model);
        }

        var assignedRole = model.Role == "Buyer" ? "Buyer" : "Producer";
        string? validIdFileName = null;

        if (model.ValidIdFile != null && model.ValidIdFile.Length > 0)
        {
            var allowed = new[] { ".jpg", ".jpeg", ".png", ".pdf" };
            var ext = Path.GetExtension(model.ValidIdFile.FileName).ToLowerInvariant();
            if (!allowed.Contains(ext))
            {
                ModelState.AddModelError(nameof(model.ValidIdFile), "Upload a JPG, PNG, or PDF file for your valid ID.");
                return View(model);
            }

            var uploadsDir = Path.Combine(_env.WebRootPath, "uploads", "ids");
            Directory.CreateDirectory(uploadsDir);
            validIdFileName = $"{Guid.NewGuid():N}{ext}";
            var fullPath = Path.Combine(uploadsDir, validIdFileName);
            using var stream = new FileStream(fullPath, FileMode.Create);
            await model.ValidIdFile.CopyToAsync(stream);
        }

        var user = new ApplicationUser
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            EmailConfirmed = true,
            FullName = model.FullName.Trim(),
            MobileNumber = normalizedMobile,
            Region = model.Region,
            City = model.City.Trim(),
            VerificationStatus = assignedRole == "Producer" ? "Pending" : "None",
            ValidIdPath = validIdFileName
        };

        var result = await _userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return View(model);
        }

        await _userManager.AddToRoleAsync(user, assignedRole);
        await _signInManager.SignInAsync(user, isPersistent: true);

        TempData["Success"] = assignedRole == "Producer"
            ? "Account created! Your producer verification is pending admin approval."
            : "Welcome to FarmSpect!";

        return RedirectToAction("Index", "Home");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }
}