using FarmSpect.Data;
using FarmSpect.Models;
using FarmSpect.Services;
using FarmSpect.ViewModels;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace FarmSpect.Tests;

[TestFixture]
public class PriceLogServiceTests
{
    private static ApplicationDbContext CreateInMemoryDb()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    private static async Task SeedCropAsync(ApplicationDbContext db, int id = 1, decimal min = 30m, decimal max = 80m)
    {
        db.Crops.Add(new Crop
        {
            Id = id,
            NameEn = "Tomato",
            NameTl = "Kamatis",
            Category = "Vegetable",
            BaselineMin = min,
            BaselineMax = max
        });
        await db.SaveChangesAsync();
    }

    [Test]
    public async Task CreatePriceLogAsync_SavesAsActive_WhenWithinBaseline()
    {
        // Arrange
        using var db = CreateInMemoryDb();
        await SeedCropAsync(db, id: 1, min: 30m, max: 80m);
        var service = new PriceLogService(db);
        var model = new CreatePriceLogViewModel
        {
            CropId = 1,
            PricePerKg = 50m,
            Region = "CAR",
            City = PhilippineLocations.RegionsAndCities["CAR"].First()
        };

        // Act
        var (success, isFlagged, error) = await service.CreatePriceLogAsync(model, "producer-1");

        // Assert
        Assert.That(success, Is.True);
        Assert.That(isFlagged, Is.False);
        Assert.That(error, Is.Null);
        var saved = await db.PriceLogs.SingleAsync();
        Assert.That(saved.Status, Is.EqualTo("Active"));
    }

    [Test]
    public async Task CreatePriceLogAsync_FlagsAsOutlier_WhenOutsideBaseline()
    {
        // Arrange (edge case: extreme price with < 3 regional logs)
        using var db = CreateInMemoryDb();
        await SeedCropAsync(db, id: 1, min: 30m, max: 80m);
        var service = new PriceLogService(db);
        var model = new CreatePriceLogViewModel
        {
            CropId = 1,
            PricePerKg = 500m,
            Region = "CAR",
            City = PhilippineLocations.RegionsAndCities["CAR"].First()
        };

        // Act
        var (success, isFlagged, _) = await service.CreatePriceLogAsync(model, "producer-1");

        // Assert
        Assert.That(success, Is.True);
        Assert.That(isFlagged, Is.True);
        var saved = await db.PriceLogs.SingleAsync();
        Assert.That(saved.Status, Is.EqualTo("Flagged"));
        Assert.That(saved.IsFlaggedOutlier, Is.True);
    }

    [Test]
    public async Task CreatePriceLogAsync_ReturnsError_WhenCropDoesNotExist()
    {
        // Arrange (edge case: invalid CropId)
        using var db = CreateInMemoryDb();
        var service = new PriceLogService(db);
        var model = new CreatePriceLogViewModel
        {
            CropId = 999,
            PricePerKg = 50m,
            Region = "CAR",
            City = PhilippineLocations.RegionsAndCities["CAR"].First()
        };

        // Act
        var (success, _, error) = await service.CreatePriceLogAsync(model, "producer-1");

        // Assert
        Assert.That(success, Is.False);
        Assert.That(error, Is.EqualTo("Selected crop was not found."));
    }

    [Test]
    public async Task UpdatePriceLogAsync_Succeeds_WhenOwnerAndWithin24Hours()
    {
        // Arrange
        using var db = CreateInMemoryDb();
        await SeedCropAsync(db, id: 1, min: 30m, max: 80m);
        var city = PhilippineLocations.RegionsAndCities["CAR"].First();
        db.PriceLogs.Add(new PriceLog
        {
            Id = 10,
            CropId = 1,
            ProducerId = "producer-1",
            PricePerKg = 45m,
            Region = "CAR",
            City = city,
            Status = "Active",
            CreatedAt = DateTime.UtcNow.AddHours(-2)
        });
        await db.SaveChangesAsync();

        var service = new PriceLogService(db);
        var model = new EditPriceLogViewModel
        {
            Id = 10,
            CropId = 1,
            PricePerKg = 55m,
            Region = "CAR",
            City = city
        };

        // Act
        var (success, isFlagged, error) = await service.UpdatePriceLogAsync(model, "producer-1", isAdmin: false);

        // Assert
        Assert.That(success, Is.True);
        Assert.That(isFlagged, Is.False);
        Assert.That(error, Is.Null);
        var updated = await db.PriceLogs.FindAsync(10);
        Assert.That(updated!.PricePerKg, Is.EqualTo(55m));
    }

    [Test]
    public async Task UpdatePriceLogAsync_ReturnsWindowExpired_WhenOlderThan24Hours()
    {
        // Arrange (edge case: expired 24-hour edit window)
        using var db = CreateInMemoryDb();
        await SeedCropAsync(db, id: 1);
        var city = PhilippineLocations.RegionsAndCities["CAR"].First();
        db.PriceLogs.Add(new PriceLog
        {
            Id = 11,
            CropId = 1,
            ProducerId = "producer-1",
            PricePerKg = 45m,
            Region = "CAR",
            City = city,
            Status = "Active",
            CreatedAt = DateTime.UtcNow.AddHours(-25)
        });
        await db.SaveChangesAsync();

        var service = new PriceLogService(db);
        var model = new EditPriceLogViewModel { Id = 11, CropId = 1, PricePerKg = 55m, Region = "CAR", City = city };

        // Act
        var (success, _, error) = await service.UpdatePriceLogAsync(model, "producer-1", isAdmin: false);

        // Assert
        Assert.That(success, Is.False);
        Assert.That(error, Is.EqualTo("WINDOW_EXPIRED"));
    }

    [Test]
    public async Task DeletePriceLogAsync_Fails_WhenUserIsNotOwner()
    {
        // Arrange (edge case: unauthorized delete attempt)
        using var db = CreateInMemoryDb();
        db.PriceLogs.Add(new PriceLog
        {
            Id = 12,
            CropId = 1,
            ProducerId = "producer-1",
            PricePerKg = 50m,
            Region = "CAR",
            City = "Baguio",
            Status = "Active",
            CreatedAt = DateTime.UtcNow.AddHours(-1)
        });
        await db.SaveChangesAsync();

        var service = new PriceLogService(db);

        // Act
        var (success, error) = await service.DeletePriceLogAsync(12, "other-user", isAdmin: false);

        // Assert
        Assert.That(success, Is.False);
        Assert.That(error, Is.EqualTo("You do not have permission to delete this log."));
    }

    [Test]
    public async Task DeletePriceLogAsync_SoftDeletes_WhenAdminBypasses24HourWindow()
    {
        // Arrange
        using var db = CreateInMemoryDb();
        db.PriceLogs.Add(new PriceLog
        {
            Id = 13,
            CropId = 1,
            ProducerId = "producer-1",
            PricePerKg = 50m,
            Region = "CAR",
            City = "Baguio",
            Status = "Active",
            CreatedAt = DateTime.UtcNow.AddHours(-48)
        });
        await db.SaveChangesAsync();

        var service = new PriceLogService(db);

        // Act
        var (success, error) = await service.DeletePriceLogAsync(13, "admin-1", isAdmin: true);

        // Assert
        Assert.That(success, Is.True);
        Assert.That(error, Is.Null);
        var deleted = await db.PriceLogs.FindAsync(13);
        Assert.That(deleted!.Status, Is.EqualTo("Removed"));
    }
}