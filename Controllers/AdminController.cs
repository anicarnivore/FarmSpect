using FarmSpect.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FarmSpect.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly AdminService _adminService;
        private readonly IWebHostEnvironment _env;

        public AdminController(AdminService adminService, IWebHostEnvironment env)
        {
            _adminService = adminService;
            _env = env;
        }

        // GET: /Admin
        public async Task<IActionResult> Index()
        {
            var viewModel = await _adminService.GetDashboardAsync();
            return View(viewModel);
        }

        // POST: /Admin/ApproveProducer
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveProducer(string userId)
        {
            var success = await _adminService.ApproveProducerAsync(userId);
            if (!success) return NotFound();

            TempData["Success"] = "Producer verified successfully.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Admin/RejectProducer
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectProducer(string userId)
        {
            var success = await _adminService.RejectProducerAsync(userId);
            if (!success) return NotFound();

            TempData["SuccessMessage"] = "Producer request rejected.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Admin/RemovePriceLog
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemovePriceLog(int logId)
        {
            var success = await _adminService.RemovePriceLogAsync(logId);
            if (!success) return NotFound();

            TempData["SuccessMessage"] = "Price log removed.";
            return RedirectToAction(nameof(Index));
        }

                // GET: /Admin/ViewValidId?userId=...
        [HttpGet]
        public async Task<IActionResult> ViewValidId(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId)) return NotFound();

            var validIdPath = await _adminService.GetProducerValidIdPathAsync(userId);
            if (string.IsNullOrWhiteSpace(validIdPath)) return NotFound();

            var fileName = Path.GetFileName(validIdPath);
            var fullPath = Path.Combine(_env.WebRootPath, "uploads", "ids", fileName);
            if (!System.IO.File.Exists(fullPath)) return NotFound();

            var contentType = Path.GetExtension(fileName).ToLowerInvariant() switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".pdf" => "application/pdf",
                _ => "application/octet-stream"
            };

            return PhysicalFile(fullPath, contentType);
        }
    }
}