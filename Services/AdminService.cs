using FarmSpect.Data;
using FarmSpect.Models;
using FarmSpect.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace FarmSpect.Services
{
    public class AdminService
    {
        private readonly ApplicationDbContext _context;
        public AdminService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<AdminDashboardViewModel> GetDashboardAsync()
        {
            var pendingProducers = await _context.Users
                .Where(u => u.VerificationStatus == "Pending")
                .Select(u => new PendingProducerItemViewModel
                {
                    UserId = u.Id,
                    FullName = u.FullName,
                    MobileNumber = u.MobileNumber,
                    City = u.City,
                    Region = u.Region,
                    ValidIdPath = u.ValidIdPath ?? string.Empty
                })
                .ToListAsync();

            var priceLogs = await _context.PriceLogs
                .Include(p => p.Crop)
                .Include(p => p.Producer)
                .Where(p => p.Status != "Removed")
                .OrderByDescending(p => p.IsFlaggedOutlier)
                .ThenByDescending(p => p.CreatedAt)
                .Select(p => new AdminPriceLogItemViewModel
                {
                    Id = p.Id,
                    CropName = p.Crop != null ? p.Crop.NameEn : "Unknown",
                    PricePerKg = p.PricePerKg,
                    City = p.City,
                    Region = p.Region,
                    ProducerName = p.Producer != null ? p.Producer.FullName : "Unknown",
                    IsFlaggedOutlier = p.IsFlaggedOutlier,
                    Status = p.Status,
                    CreatedAt = p.CreatedAt
                })
                .ToListAsync();

            return new AdminDashboardViewModel
            {
                PendingProducers = pendingProducers,
                PriceLogs = priceLogs
            };
        }

        public async Task<bool> ApproveProducerAsync(string UserId)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == UserId);
            if (user == null) return false;

            user.VerificationStatus = "Verified";
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> RejectProducerAsync(string UserId)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == UserId);
            if (user == null) return false;

            user.VerificationStatus = "Rejected";
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> RemovePriceLogAsync(int logId)
        {
            var log = await _context.PriceLogs.FindAsync(logId);
            if (log == null) return false;

            log.Status = "Removed";
            log.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return true;
        }
        public async Task<string?> GetProducerValidIdPathAsync(string userId)
        {
            return await _context.Users
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => u.ValidIdPath)
                .FirstOrDefaultAsync();
        }
    }
}
