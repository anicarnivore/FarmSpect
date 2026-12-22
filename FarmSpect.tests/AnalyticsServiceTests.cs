using FarmSpect.Models;
using FarmSpect.Services;
using FarmSpect.ViewModels;
using NUnit.Framework;

namespace FarmSpect.Tests;

[TestFixture]
public class AnalyticsServiceTests
{
    [Test]
    public void ComputeStats_ReturnsCorrectMinAvgMax_WhenLogsExist()
    {
        // Arrange
        var logs = new List<PriceLog>
        {
            new() { PricePerKg = 40m, CreatedAt = DateTime.UtcNow.AddHours(-2) },
            new() { PricePerKg = 50m, CreatedAt = DateTime.UtcNow.AddHours(-1) },
            new() { PricePerKg = 60m, CreatedAt = DateTime.UtcNow }
        };

        // Act
        var stats = AnalyticsService.ComputeStats(logs);

        // Assert
        Assert.That(stats.HasData, Is.True);
        Assert.That(stats.LogCount, Is.EqualTo(3));
        Assert.That(stats.MinPrice, Is.EqualTo(40m));
        Assert.That(stats.AvgPrice, Is.EqualTo(50m));
        Assert.That(stats.MaxPrice, Is.EqualTo(60m));
    }

    [Test]
    public void ComputeStats_ReturnsHasDataFalse_WhenLogListIsEmpty()
    {
        // Arrange (edge case: no logs)
        var logs = new List<PriceLog>();

        // Act
        var stats = AnalyticsService.ComputeStats(logs);

        // Assert
        Assert.That(stats.HasData, Is.False);
        Assert.That(stats.LogCount, Is.EqualTo(0));
    }

    [Test]
    public void EvaluateOffer_ReturnsInvalid_WhenOfferIsZeroOrNegative()
    {
        // Arrange (edge case: non-positive offer)
        var benchmark = new PriceStatsViewModel { HasData = true, MinPrice = 40m, AvgPrice = 50m, MaxPrice = 60m };

        // Act
        var result = AnalyticsService.EvaluateOffer(0m, benchmark);

        // Assert
        Assert.That(result.IsValid, Is.False);
        Assert.That(result.ErrorMessage, Is.EqualTo("Offer must be greater than ₱0."));
    }

    [Test]
    public void EvaluateOffer_ReturnsBelow_WhenOfferIsBelowFairFloor()
    {
        // Arrange
        var benchmark = new PriceStatsViewModel { HasData = true, MinPrice = 40m, AvgPrice = 50m, MaxPrice = 60m };

        // Act
        var result = AnalyticsService.EvaluateOffer(35m, benchmark);

        // Assert
        Assert.That(result.IsValid, Is.True);
        Assert.That(result.VerdictCode, Is.EqualTo("below"));
    }

    [Test]
    public void EvaluateOffer_ReturnsFair_WhenOfferIsNearAverage()
    {
        // Arrange
        var benchmark = new PriceStatsViewModel { HasData = true, MinPrice = 40m, AvgPrice = 50m, MaxPrice = 60m };

        // Act
        var result = AnalyticsService.EvaluateOffer(50m, benchmark);

        // Assert
        Assert.That(result.IsValid, Is.True);
        Assert.That(result.VerdictCode, Is.EqualTo("fair"));
    }

    [Test]
    public void EvaluateOffer_ReturnsStrong_WhenOfferIsAboveStrongThreshold()
    {
        // Arrange
        var benchmark = new PriceStatsViewModel { HasData = true, MinPrice = 40m, AvgPrice = 50m, MaxPrice = 60m };

        // Act
        var result = AnalyticsService.EvaluateOffer(60m, benchmark);

        // Assert
        Assert.That(result.IsValid, Is.True);
        Assert.That(result.VerdictCode, Is.EqualTo("strong"));
    }

    [Test]
    public void NormalizeTab_DefaultsToCompare_WhenTabIsUnknownOrNull()
    {
        // Arrange & Act
        var nullResult = AnalyticsService.NormalizeTab(null);
        var cityResult = AnalyticsService.NormalizeTab("  CITY ");
        var regionResult = AnalyticsService.NormalizeTab("region");

        // Assert
        Assert.That(nullResult, Is.EqualTo("compare"));
        Assert.That(cityResult, Is.EqualTo("city"));
        Assert.That(regionResult, Is.EqualTo("region"));
    }

    [Test]
    public void ComputeNcrSpread_ReturnsNull_WhenNcrAverageIsMissing()
    {
        // Arrange (edge case: no NCR benchmark)
        var breakdown = new List<RegionComparisonRowViewModel>();

        // Act
        var spread = AnalyticsService.ComputeNcrSpread("compare", "CAR", breakdown, ncrAvg: null);

        // Assert
        Assert.That(spread, Is.Null);
    }
}