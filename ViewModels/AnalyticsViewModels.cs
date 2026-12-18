namespace FarmSpect.ViewModels;

public class AnalyticsDashboardViewModel
{
    // Active filter selections
    public int SelectedCropId { get; set; }
    public string SelectedTab { get; set; } = "compare"; // "city", "region", "compare"
    public string SelectedRegion { get; set; } = "CAR";
    public string SelectedCity { get; set; } = "La Trinidad";

    // Current crop display
    public string SelectedCropNameEn { get; set; } = string.Empty;
    public string SelectedCropNameTl { get; set; } = string.Empty;
    public string SelectedCropCategory { get; set; } = string.Empty;
    public decimal SelectedCropBaselineMin { get; set; }
    public decimal SelectedCropBaselineMax { get; set; }

    // Dropdown options
    public List<CropOptionViewModel> Crops { get; set; } = new();
    public List<string> AvailableRegions { get; set; } = new();
    public Dictionary<string, List<string>> CitiesByRegion { get; set; } = new();

    // Primary KPI summary for the active tab/scope
    public PriceStatsViewModel Summary { get; set; } = new();

    // Tab-specific breakdown rows
    public List<CityComparisonRowViewModel> CityBreakdown { get; set; } = new();
    public List<RegionComparisonRowViewModel> RegionBreakdown { get; set; } = new();
    public List<RecentLogRowViewModel> RecentLogs { get; set; } = new();

    // Farmgate-to-NCR Price Spread (Image 3 - Function 5)
    public NcrSpreadViewModel? NcrSpread { get; set; }

    // Offer Checker (Image 3 - Function 5)
    public string OfferBenchmarkLabel { get; set; } = string.Empty;
    public PriceStatsViewModel OfferBenchmark { get; set; } = new();
    public decimal? OfferInput { get; set; }
    public OfferEvaluationViewModel? OfferResult { get; set; }

    // Context metadata
    public bool IsTagalog { get; set; }
    public DateTime GeneratedAtUtc { get; set; } = DateTime.UtcNow;
}

public class CropOptionViewModel
{
    public int Id { get; set; }
    public string NameEn { get; set; } = string.Empty;
    public string NameTl { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int ActiveLogCount { get; set; }
}

public class PriceStatsViewModel
{
    public bool HasData { get; set; }
    public int LogCount { get; set; }
    public decimal MinPrice { get; set; }
    public decimal AvgPrice { get; set; }
    public decimal MaxPrice { get; set; }
    public DateTime? LatestLoggedAtUtc { get; set; }
}

public class CityComparisonRowViewModel
{
    public string City { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public int LogCount { get; set; }
    public decimal MinPrice { get; set; }
    public decimal AvgPrice { get; set; }
    public decimal MaxPrice { get; set; }
    public DateTime LatestLoggedAtUtc { get; set; }
}

public class RegionComparisonRowViewModel
{
    public string Region { get; set; } = string.Empty;
    public bool HasData { get; set; }
    public int LogCount { get; set; }
    public decimal MinPrice { get; set; }
    public decimal AvgPrice { get; set; }
    public decimal MaxPrice { get; set; }
    public decimal? SpreadVsNcrPeso { get; set; }
    public decimal? SpreadVsNcrPercent { get; set; }
    public DateTime? LatestLoggedAtUtc { get; set; }
}

public class RecentLogRowViewModel
{
    public int Id { get; set; }
    public decimal PricePerKg { get; set; }
    public string City { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public string ProducerName { get; set; } = string.Empty;
    public bool IsVerifiedProducer { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public class NcrSpreadViewModel
{
    public string SourceRegion { get; set; } = string.Empty;
    public decimal LocalAvg { get; set; }
    public decimal NcrAvg { get; set; }
    public decimal SpreadPeso { get; set; }
    public decimal SpreadPercent { get; set; }
}

public class OfferEvaluationViewModel
{
    public bool IsValid { get; set; }
    public string? ErrorMessage { get; set; }
    public decimal OfferPrice { get; set; }
    public string VerdictCode { get; set; } = string.Empty; // "below", "fair", "strong"
    public decimal DiffFromAvgPeso { get; set; }
    public decimal DiffFromAvgPercent { get; set; }
    public decimal RecommendedFairFloor { get; set; }
    public decimal BenchmarkMin { get; set; }
    public decimal BenchmarkAvg { get; set; }
    public decimal BenchmarkMax { get; set; }
}
