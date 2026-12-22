using FarmSpect.Data;
using FarmSpect.Models;
using FarmSpect.Services;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;

namespace FarmSpect.Tests;

[TestFixture]
public class AdminServiceTests
{
    private static ApplicationDbContext CreateInMemoryDb()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }

    [Test]
    public async Task ApproveProducerAsync_SetsStatusToVerified_WhenProducerExists()
    {
        // Arrange
        using var db = CreateInMemoryDb();
        var user = new ApplicationUser
        {
            Id = "user-1",
            UserName = "farmer@test.ph",
            Email = "farmer@test.ph",
            VerificationStatus = "Pending"
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var service = new AdminService(db);

        // Act
        var result = await service.ApproveProducerAsync("user-1");

        // Assert
        Assert.That(result, Is.True);
        var updated = await db.Users.FindAsync("user-1");
        Assert.That(updated!.VerificationStatus, Is.EqualTo("Verified"));
    }

    [Test]
    public async Task RejectProducerAsync_SetsStatusToRejected_WhenProducerExists()
    {
        // Arrange
        using var db = CreateInMemoryDb();
        var user = new ApplicationUser
        {
            Id = "user-2",
            UserName = "pending@test.ph",
            Email = "pending@test.ph",
            VerificationStatus = "Pending"
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var service = new AdminService(db);

        // Act
        var result = await service.RejectProducerAsync("user-2");

        // Assert
        Assert.That(result, Is.True);
        var updated = await db.Users.FindAsync("user-2");
        Assert.That(updated!.VerificationStatus, Is.EqualTo("Rejected"));
    }

    [Test]
    public async Task ApproveProducerAsync_ReturnsFalse_WhenUserDoesNotExist()
    {
        // Arrange (edge case: invalid user ID)
        using var db = CreateInMemoryDb();
        var service = new AdminService(db);

        // Act
        var result = await service.ApproveProducerAsync("missing-user-id");

        // Assert
        Assert.That(result, Is.False);
    }

    [Test]
    public async Task RemovePriceLogAsync_SetsStatusToRemoved_WhenLogExists()
    {
        // Arrange
        using var db = CreateInMemoryDb();
        var log = new PriceLog
        {
            Id = 1,
            CropId = 1,
            ProducerId = "user-1",
            PricePerKg = 50m,
            Status = "Active",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        db.PriceLogs.Add(log);
        await db.SaveChangesAsync();

        var service = new AdminService(db);

        // Act
        var result = await service.RemovePriceLogAsync(1);

        // Assert
        Assert.That(result, Is.True);
        var updated = await db.PriceLogs.FindAsync(1);
        Assert.That(updated!.Status, Is.EqualTo("Removed"));
    }

    [Test]
    public async Task RemovePriceLogAsync_ReturnsFalse_WhenLogDoesNotExist()
    {
        // Arrange (edge case: invalid log ID)
        using var db = CreateInMemoryDb();
        var service = new AdminService(db);

        // Act
        var result = await service.RemovePriceLogAsync(999);

        // Assert
        Assert.That(result, Is.False);
    }
}