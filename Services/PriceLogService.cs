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
    }
}