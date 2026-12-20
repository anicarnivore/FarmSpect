using FarmSpect.Data;
using FarmSpect.Models;
using FarmSpect.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace FarmSpect.Services;

public class AnalyticsService
{
    private readonly ApplicationDbContext _context;

    public AnalyticsService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<AnalyticsDashboardViewModel> BuildDashboardAsync(
        int? cropId,
        string? tab,
        string? region,
        string? city,
        decimal? offer,
        ApplicationUser? currentUser,
        bool isTagalog)
    {
        var normalizedTab = NormalizeTab(tab);

        // Load all crops plus count of active verified logs so dropdown displays live availability
        var cropLogCounts = await _context.PriceLogs
            .AsNoTracking()
            .Where(p => p.Status == "Active" && !p.IsFlaggedOutlier)
            .GroupBy(p => p.CropId)
            .Select(g => new { CropId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CropId, x => x.Count);

        var crops = await _context.Crops
            .AsNoTracking()
            .OrderBy(c => c.Id)
            .ToListAsync();

        var cropOptions = crops.Select(c => new CropOptionViewModel
        {
            Id = c.Id,
            NameEn = c.NameEn,
            NameTl = c.NameTl,
            Category = c.Category,
            ActiveLogCount = cropLogCounts.GetValueOrDefault(c.Id, 0)
        }).ToList();

        // Pick requested crop, or default to first crop with active data, or first crop overall
        var selectedCrop = crops.FirstOrDefault(c => c.Id == cropId)
            ?? crops.FirstOrDefault(c => cropLogCounts.GetValueOrDefault(c.Id, 0) > 0)
            ?? crops.FirstOrDefault();

        // Resolve valid Region and City (defaulting to current user's location when not explicitly passed)
        var fallbackRegion = currentUser != null && PhilippineLocations.RegionsAndCities.ContainsKey(currentUser.Region)
            ? currentUser.Region
            : "CAR";

        var selectedRegion = !string.IsNullOrWhiteSpace(region) && PhilippineLocations.RegionsAndCities.ContainsKey(region)
            ? region
            : fallbackRegion;

        var citiesInRegion = PhilippineLocations.RegionsAndCities[selectedRegion];

        string selectedCity;
        if (!string.IsNullOrWhiteSpace(city) && citiesInRegion.Contains(city))
        {
            selectedCity = city;
        }
        else if (currentUser != null && currentUser.Region == selectedRegion && citiesInRegion.Contains(currentUser.City))
        {
            selectedCity = currentUser.City;
        }
        else
        {
            selectedCity = citiesInRegion.First();
        }

        var vm = new AnalyticsDashboardViewModel
        {
            SelectedCropId = selectedCrop?.Id ?? 0,
            SelectedTab = normalizedTab,
            SelectedRegion = selectedRegion,
            SelectedCity = selectedCity,
            SelectedCropNameEn = selectedCrop?.NameEn ?? string.Empty,
            SelectedCropNameTl = selectedCrop?.NameTl ?? string.Empty,
            SelectedCropCategory = selectedCrop?.Category ?? string.Empty,
            SelectedCropBaselineMin = selectedCrop?.BaselineMin ?? 0,
            SelectedCropBaselineMax = selectedCrop?.BaselineMax ?? 0,
            Crops = cropOptions,
            AvailableRegions = PhilippineLocations.Regions.ToList(),
            CitiesByRegion = PhilippineLocations.RegionsAndCities.ToDictionary(k => k.Key, v => v.Value.ToList()),
            IsTagalog = isTagalog,
            OfferInput = offer,
            GeneratedAtUtc = DateTime.UtcNow
        };

        if (selectedCrop == null)
        {
            return vm;
        }

        // Fetch all active, non-flagged logs for this crop across Luzon (clean, single query)
        var activeCropLogs = await _context.PriceLogs
            .AsNoTracking()
            .Include(p => p.Producer)
            .Where(p => p.CropId == selectedCrop.Id && p.Status == "Active" && !p.IsFlaggedOutlier)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

        // Precompute NCR average for Farmgate-to-NCR Price Spread calculations
        var ncrLogs = activeCropLogs.Where(p => p.Region == "NCR").ToList();
        decimal? ncrAvg = ncrLogs.Count > 0 ? Math.Round(ncrLogs.Average(p => p.PricePerKg), 2) : null;

        // Always build the 4-region breakdown (used by Compare Regions tab and NCR Spread)
        vm.RegionBreakdown = PhilippineLocations.Regions.Select(reg =>
        {
            var regLogs = activeCropLogs.Where(p => p.Region == reg).ToList();
            if (regLogs.Count == 0)
            {
                return new RegionComparisonRowViewModel
                {
                    Region = reg,
                    HasData = false
                };
            }

            var avg = Math.Round(regLogs.Average(p => p.PricePerKg), 2);
            decimal? spreadPeso = null;
            decimal? spreadPct = null;

            if (ncrAvg.HasValue && reg != "NCR" && avg > 0)
            {
                spreadPeso = Math.Round(ncrAvg.Value - avg, 2);
                spreadPct = Math.Round((spreadPeso.Value / avg) * 100m, 1);
            }

            return new RegionComparisonRowViewModel
            {
                Region = reg,
                HasData = true,
                LogCount = regLogs.Count,
                MinPrice = regLogs.Min(p => p.PricePerKg),
                AvgPrice = avg,
                MaxPrice = regLogs.Max(p => p.PricePerKg),
                SpreadVsNcrPeso = spreadPeso,
                SpreadVsNcrPercent = spreadPct,
                LatestLoggedAtUtc = regLogs.Max(p => p.CreatedAt)
            };
        }).ToList();

        // Filter logs according to the active tab (Same City / Same Region / Compare Regions)
        List<PriceLog> scopedLogs;
        if (normalizedTab == "city")
        {
            scopedLogs = activeCropLogs
                .Where(p => p.Region == selectedRegion &&
                            string.Equals(p.City, selectedCity, StringComparison.OrdinalIgnoreCase))
                .ToList();

            vm.OfferBenchmarkLabel = $"{selectedCity}, {selectedRegion}";
        }
        else if (normalizedTab == "region")
        {
            scopedLogs = activeCropLogs
                .Where(p => p.Region == selectedRegion)
                .ToList();

            vm.CityBreakdown = scopedLogs
                .GroupBy(p => p.City)
                .Select(g => new CityComparisonRowViewModel
                {
                    City = g.Key,
                    Region = selectedRegion,
                    LogCount = g.Count(),
                    MinPrice = g.Min(p => p.PricePerKg),
                    AvgPrice = Math.Round(g.Average(p => p.PricePerKg), 2),
                    MaxPrice = g.Max(p => p.PricePerKg),
                    LatestLoggedAtUtc = g.Max(p => p.CreatedAt)
                })
                .OrderBy(c => c.AvgPrice)
                .ToList();

            vm.OfferBenchmarkLabel = selectedRegion;
        }
        else // "compare"
        {
            scopedLogs = activeCropLogs;
            vm.OfferBenchmarkLabel = "Luzon (CAR, R-III, R-IV-A, NCR)";
        }

        vm.Summary = ComputeStats(scopedLogs);
        vm.RecentLogs = scopedLogs
            .Take(15)
            .Select(p => new RecentLogRowViewModel
            {
                Id = p.Id,
                PricePerKg = p.PricePerKg,
                City = p.City,
                Region = p.Region,
                ProducerName = p.Producer?.FullName ?? "Verified Farmer",
                IsVerifiedProducer = p.Producer?.VerificationStatus == "Verified",
                CreatedAtUtc = p.CreatedAt
            })
            .ToList();

        // Farmgate-to-NCR Price Spread card
        vm.NcrSpread = ComputeNcrSpread(normalizedTab, selectedRegion, vm.RegionBreakdown, ncrAvg);

        // Offer Checker benchmark: uses the active tab's summary (or selected region if comparing regions and region has data)
        if (normalizedTab == "compare")
        {
            var selectedRegionLogs = activeCropLogs.Where(p => p.Region == selectedRegion).ToList();
            if (selectedRegionLogs.Count > 0)
            {
                vm.OfferBenchmark = ComputeStats(selectedRegionLogs);
                vm.OfferBenchmarkLabel = selectedRegion;
            }
            else
            {
                vm.OfferBenchmark = vm.Summary;
            }
        }
        else
        {
            vm.OfferBenchmark = vm.Summary;
        }

        if (offer.HasValue)
        {
            vm.OfferResult = EvaluateOffer(offer.Value, vm.OfferBenchmark);
        }

        return vm;
    }

    public static PriceStatsViewModel ComputeStats(IReadOnlyCollection<PriceLog> logs)
    {
        if (logs.Count == 0)
        {
            return new PriceStatsViewModel { HasData = false };
        }

        return new PriceStatsViewModel
        {
            HasData = true,
            LogCount = logs.Count,
            MinPrice = logs.Min(p => p.PricePerKg),
            AvgPrice = Math.Round(logs.Average(p => p.PricePerKg), 2),
            MaxPrice = logs.Max(p => p.PricePerKg),
            LatestLoggedAtUtc = logs.Max(p => p.CreatedAt)
        };
    }

    public static NcrSpreadViewModel? ComputeNcrSpread(
        string tab,
        string selectedRegion,
        List<RegionComparisonRowViewModel> regionBreakdown,
        decimal? ncrAvg)
    {
        if (!ncrAvg.HasValue)
        {
            return null;
        }

        RegionComparisonRowViewModel? sourceRow;
        if (tab == "compare")
        {
            // Highlight the widest non-NCR farmgate-to-NCR spread (e.g. highland CAR vs NCR)
            sourceRow = regionBreakdown
                .Where(r => r.Region != "NCR" && r.HasData && r.AvgPrice > 0)
                .OrderByDescending(r => ncrAvg.Value - r.AvgPrice)
                .FirstOrDefault();
        }
        else
        {
            if (selectedRegion == "NCR")
            {
                // When user is viewing NCR, compare against the lowest-cost farmgate supply region
                sourceRow = regionBreakdown
                    .Where(r => r.Region != "NCR" && r.HasData && r.AvgPrice > 0)
                    .OrderBy(r => r.AvgPrice)
                    .FirstOrDefault();
            }
            else
            {
                sourceRow = regionBreakdown
                    .FirstOrDefault(r => r.Region == selectedRegion && r.HasData && r.AvgPrice > 0);
            }
        }

        if (sourceRow == null)
        {
            return null;
        }

        var spreadPeso = Math.Round(ncrAvg.Value - sourceRow.AvgPrice, 2);
        var spreadPct = Math.Round((spreadPeso / sourceRow.AvgPrice) * 100m, 1);

        return new NcrSpreadViewModel
        {
            SourceRegion = sourceRow.Region,
            LocalAvg = sourceRow.AvgPrice,
            NcrAvg = ncrAvg.Value,
            SpreadPeso = spreadPeso,
            SpreadPercent = spreadPct
        };
    }

    public static OfferEvaluationViewModel EvaluateOffer(decimal offerPrice, PriceStatsViewModel benchmark)
    {
        if (offerPrice <= 0)
        {
            return new OfferEvaluationViewModel
            {
                IsValid = false,
                OfferPrice = offerPrice,
                ErrorMessage = "Offer must be greater than ₱0."
            };
        }

        if (!benchmark.HasData || benchmark.AvgPrice <= 0)
        {
            return new OfferEvaluationViewModel
            {
                IsValid = false,
                OfferPrice = offerPrice,
                ErrorMessage = "No verified benchmark data available for this selection."
            };
        }

        var avg = benchmark.AvgPrice;
        var min = benchmark.MinPrice;
        var max = benchmark.MaxPrice;

        var fairFloor = Math.Round(avg * 0.85m, 2);
        if (min < avg && min > fairFloor)
        {
            fairFloor = min;
        }

        var strongThreshold = Math.Round(avg * 1.05m, 2);
        var diffPeso = Math.Round(offerPrice - avg, 2);
        var diffPercent = Math.Round((diffPeso / avg) * 100m, 1);

        string verdict;
        if (offerPrice < Math.Round(avg * 0.85m, 2) || (min < avg && offerPrice < min))
        {
            verdict = "below";
        }
        else if (offerPrice > strongThreshold || (max > avg && offerPrice >= max))
        {
            verdict = "strong";
        }
        else
        {
            verdict = "fair";
        }

        return new OfferEvaluationViewModel
        {
            IsValid = true,
            OfferPrice = Math.Round(offerPrice, 2),
            VerdictCode = verdict,
            DiffFromAvgPeso = diffPeso,
            DiffFromAvgPercent = diffPercent,
            RecommendedFairFloor = fairFloor,
            BenchmarkMin = min,
            BenchmarkAvg = avg,
            BenchmarkMax = max
        };
    }

    public static string NormalizeTab(string? tab)
    {
        return tab?.Trim().ToLowerInvariant() switch
        {
            "city" => "city",
            "region" => "region",
            _ => "compare"
        };
    }
}
