using FarmSpect.Data;
using Microsoft.EntityFrameworkCore;
using FarmSpect.ViewModels;
using FarmSpect.Models;

namespace FarmSpect.Services
{
    public class PriceLogService
    {
        private readonly ApplicationDbContext _context;

        public PriceLogService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<PriceBoardViewModel> GetPriceBoardAsync(string? region, string lang = "EN")
        {
            var query = _context.PriceLogs
                .Include(p => p.Crop)
                .Include(p => p.Producer)
                .Where(p => p.Status == "Active");

            if (!string.IsNullOrWhiteSpace(region))
            {
                query = query.Where(p => p.Region == region);
            }

            var logs = await query
                .OrderByDescending(p => p.CreatedAt)
                .Select(p => new PriceLogItemViewModel
                {
                    CropNameEn = p.Crop != null ? p.Crop.NameEn : "Unknown",
                    CropNameTl = p.Crop != null ? p.Crop.NameTl : "Hindi alam",
                    PricePerKg = p.PricePerKg,
                    City = p.City,
                    Region = p.Region,
                    ProducerName = p.Producer != null ? p.Producer.FullName : "Farmer",
                    IsVerified = p.Producer != null && p.Producer.VerificationStatus == "Verified"
                 })
                .ToListAsync();

            return new PriceBoardViewModel
            {
                SelectedRegion = region,
                Language = lang == "TL" ? "TL" : "EN",
                Logs = logs
            };
        }

        public async Task<List<CropOptionViewModel>> GetCropOptionsAsync()
        {
            return await _context.Crops
                .AsNoTracking()
                .OrderBy(c => c.Id)
                .Select(c => new CropOptionViewModel
                {
                    Id = c.Id,
                    NameEn = c.NameEn,
                    NameTl = c.NameTl,
                    Category = c.Category
                })
                .ToListAsync();
        }

        public async Task<(bool Success, bool IsFlagged, string? ErrorMessage)> CreatePriceLogAsync(
            CreatePriceLogViewModel model,
            string producerId)
        {
            var crop = await _context.Crops
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == model.CropId);

            if (crop == null)
            {
                return (false, false, "Selected crop was not found.");
            }

            if (!PhilippineLocations.RegionsAndCities.TryGetValue(model.Region, out var validCities) ||
                !validCities.Contains(model.City))
            {
                return (false, false, "Please select a valid region and city.");
            }

            // Outlier check: use Crop baseline if < 3 verified regional logs; otherwise compare to regional AVG
            var regionalPrices = await _context.PriceLogs
                .AsNoTracking()
                .Where(p => p.CropId == model.CropId &&
                            p.Region == model.Region &&
                            p.Status == "Active" &&
                            !p.IsFlaggedOutlier)
                .Select(p => p.PricePerKg)
                .ToListAsync();

            bool isOutlier;
            if (regionalPrices.Count < 3)
            {
                isOutlier = model.PricePerKg < crop.BaselineMin || model.PricePerKg > crop.BaselineMax;
            }
            else
            {
                var regionalAvg = regionalPrices.Average();
                isOutlier = model.PricePerKg < Math.Round(regionalAvg * 0.5m, 2) ||
                            model.PricePerKg > Math.Round(regionalAvg * 2.0m, 2);
            }

            var log = new PriceLog
            {
                ProducerId = producerId,
                CropId = model.CropId,
                PricePerKg = Math.Round(model.PricePerKg, 2),
                Region = model.Region,
                City = model.City,
                IsFlaggedOutlier = isOutlier,
                Status = isOutlier ? "Flagged" : "Active",
                CreatedAt = DateTime.UtcNow
            };

            _context.PriceLogs.Add(log);
            await _context.SaveChangesAsync();

            return (true, isOutlier, null);
        }

        public async Task<List<MyLogItemViewModel>> GetMyLogsAsync(string producerId, bool isAdmin)
        {
            var now = DateTime.UtcNow;
            var logs = await _context.PriceLogs
                .AsNoTracking()
                .Include(p => p.Crop)
                .Where(p => p.ProducerId == producerId && p.Status != "Removed")
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            return logs.Select(p =>
            {
                var elapsedHours = (now - p.CreatedAt).TotalHours;
                var hoursRemaining = Math.Max(0, 24.0 - elapsedHours);
                return new MyLogItemViewModel
                {
                    Id = p.Id,
                    CropId = p.CropId,
                    CropNameEn = p.Crop?.NameEn ?? "Unknown",
                    CropNameTl = p.Crop?.NameTl ?? "Hindi alam",
                    PricePerKg = p.PricePerKg,
                    City = p.City,
                    Region = p.Region,
                    Status = p.Status,
                    IsFlaggedOutlier = p.IsFlaggedOutlier,
                    CreatedAtUtc = p.CreatedAt,
                    UpdatedAtUtc = p.UpdatedAt,
                    CanModify = isAdmin || elapsedHours <= 24.0,
                    HoursRemaining = hoursRemaining
                };
            }).ToList();
        }

        public async Task<(EditPriceLogViewModel? Model, string? ErrorMessage)> GetLogForEditAsync(
            int id,
            string userId,
            bool isAdmin)
        {
            var log = await _context.PriceLogs
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id && p.Status != "Removed");

            if (log == null)
                return (null, "Price log not found.");

            if (!isAdmin && log.ProducerId != userId)
                return (null, "You do not have permission to edit this log.");

            if (!isAdmin && (DateTime.UtcNow - log.CreatedAt).TotalHours > 24.0)
                return (null, "WINDOW_EXPIRED");

            var vm = new EditPriceLogViewModel
            {
                Id = log.Id,
                CropId = log.CropId,
                PricePerKg = log.PricePerKg,
                Region = log.Region,
                City = log.City,
                CreatedAtUtc = log.CreatedAt,
                Crops = await GetCropOptionsAsync(),
                AvailableRegions = PhilippineLocations.Regions.ToList(),
                CitiesByRegion = PhilippineLocations.RegionsAndCities
                    .ToDictionary(k => k.Key, v => v.Value.ToList())
            };

            return (vm, null);
        }

        public async Task<(bool Success, bool IsFlagged, string? ErrorMessage)> UpdatePriceLogAsync(
            EditPriceLogViewModel model,
            string userId,
            bool isAdmin)
        {
            var log = await _context.PriceLogs
                .FirstOrDefaultAsync(p => p.Id == model.Id && p.Status != "Removed");

            if (log == null)
                return (false, false, "Price log not found.");

            if (!isAdmin && log.ProducerId != userId)
                return (false, false, "You do not have permission to edit this log.");

            if (!isAdmin && (DateTime.UtcNow - log.CreatedAt).TotalHours > 24.0)
                return (false, false, "WINDOW_EXPIRED");

            var crop = await _context.Crops
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == model.CropId);

            if (crop == null)
                return (false, false, "Selected crop was not found.");

            if (!PhilippineLocations.RegionsAndCities.TryGetValue(model.Region, out var validCities) ||
                !validCities.Contains(model.City))
                return (false, false, "Please select a valid region and city.");

            // Re-run outlier check excluding this log itself
            var regionalPrices = await _context.PriceLogs
                .AsNoTracking()
                .Where(p => p.Id != log.Id &&
                            p.CropId == model.CropId &&
                            p.Region == model.Region &&
                            p.Status == "Active" &&
                            !p.IsFlaggedOutlier)
                .Select(p => p.PricePerKg)
                .ToListAsync();

            bool isOutlier;
            if (regionalPrices.Count < 3)
            {
                isOutlier = model.PricePerKg < crop.BaselineMin || model.PricePerKg > crop.BaselineMax;
            }
            else
            {
                var regionalAvg = regionalPrices.Average();
                isOutlier = model.PricePerKg < Math.Round(regionalAvg * 0.5m, 2) ||
                            model.PricePerKg > Math.Round(regionalAvg * 2.0m, 2);
            }

            log.CropId = model.CropId;
            log.PricePerKg = Math.Round(model.PricePerKg, 2);
            log.Region = model.Region;
            log.City = model.City;
            log.IsFlaggedOutlier = isOutlier;
            log.Status = isOutlier ? "Flagged" : "Active";
            log.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return (true, isOutlier, null);
        }

        public async Task<(bool Success, string? ErrorMessage)> DeletePriceLogAsync(
            int id,
            string userId,
            bool isAdmin)
        {
            var log = await _context.PriceLogs
                .FirstOrDefaultAsync(p => p.Id == id && p.Status != "Removed");

            if (log == null)
                return (false, "Price log not found.");

            if (!isAdmin && log.ProducerId != userId)
                return (false, "You do not have permission to delete this log.");

            if (!isAdmin && (DateTime.UtcNow - log.CreatedAt).TotalHours > 24.0)
                return (false, "WINDOW_EXPIRED");

            log.Status = "Removed";
            log.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return (true, null);
        }
    }
}