using FarmSpect.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FarmSpect.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        // Automatically create/update the SQLite database on startup
        await context.Database.MigrateAsync();

        // 1. Seed Roles
        string[] roles = ["Admin", "Producer", "Buyer"];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        //2. Seed Demo Users 
        var admin = await EnsureUserAsync(userManager, new ApplicationUser
        {
            UserName = "admin@farmspect.ph",
            Email = "admin@farmspect.ph",
            EmailConfirmed = true,
            FullName = "FarmSpect Administrator",
            MobileNumber = "09929025256",
            City = "Manila",
            Region = "NCR",
            VerificationStatus = "Verified"
        }, "FarmSpectGroup11!", "Admin");

        var carFarmer = await EnsureUserAsync(userManager, new ApplicationUser
        {
            UserName = "farmer.car@farmspect.ph",
            Email = "farmer.car@farmspect.ph",
            EmailConfirmed = true,
            FullName = "Mang Jose Benguet",
            MobileNumber = "09170000002",
            City = "La Trinidad",
            Region = "CAR",
            VerificationStatus = "Verified"
        }, "FarmSpectGroup11!", "Producer");

        var r3Farmer = await EnsureUserAsync(userManager, new ApplicationUser
        {
            UserName = "farmer.r3@farmspect.ph",
            Email = "farmer.r3@farmspect.ph",
            EmailConfirmed = true,
            FullName = "Aling Rosa Nueva Ecija",
            MobileNumber = "09170000003",
            City = "San Jose City",
            Region = "Region III",
            VerificationStatus = "Verified"
        }, "FarmSpectGroup11!", "Producer");

        var r4aFarmer = await EnsureUserAsync(userManager, new ApplicationUser
        {
            UserName = "farmer.r4a@farmspect.ph",
            Email = "farmer.r4a@farmspect.ph",
            EmailConfirmed = true,
            FullName = "Kuya Ramon Cavite",
            MobileNumber = "09170000004",
            City = "Tagaytay",
            Region = "Region IV-A",
            VerificationStatus = "Verified"
        }, "FarmSpectGroup11!", "Producer");

        // Immediately test Admin Verification later
        await EnsureUserAsync(userManager, new ApplicationUser
        {
            UserName = "farmer.pending@farmspect.ph",
            Email = "farmer.pending@farmspect.ph",
            EmailConfirmed = true,
            FullName = "Juan Dela Cruz (Pending)",
            MobileNumber = "09170000005",
            City = "Buguias",
            Region = "CAR",
            VerificationStatus = "Pending"
        }, "FarmSpectGroup11!", "Producer");

        await EnsureUserAsync(userManager, new ApplicationUser
        {
            UserName = "buyer.ncr@farmspect.ph",
            Email = "buyer.ncr@farmspect.ph",
            EmailConfirmed = true,
            FullName = "Mark Sevilla (Buyer)",
            MobileNumber = "09170000006",
            City = "Quezon City",
            Region = "NCR",
            VerificationStatus = "None"
        }, "FarmSpectGroup11!", "Buyer");

        // 3. Seed Luzon Crops 
        if (!await context.Crops.AnyAsync())
        {
            context.Crops.AddRange(
                new Crop { NameEn = "Cabbage", NameTl = "Repolyo", Category = "Highland Vegetable", BaselineMin = 20, BaselineMax = 150 },
                new Crop { NameEn = "Carrot", NameTl = "Karot", Category = "Highland Vegetable", BaselineMin = 25, BaselineMax = 180 },
                new Crop { NameEn = "Potato", NameTl = "Patatas", Category = "Root Crop", BaselineMin = 30, BaselineMax = 180 },
                new Crop { NameEn = "Tomato", NameTl = "Kamatis", Category = "Lowland Vegetable", BaselineMin = 15, BaselineMax = 180 },
                new Crop { NameEn = "Red Onion", NameTl = "Pulang Sibuyas", Category = "Lowland Vegetable", BaselineMin = 40, BaselineMax = 250 },
                new Crop { NameEn = "Garlic", NameTl = "Bawang", Category = "Lowland Vegetable", BaselineMin = 60, BaselineMax = 250 },
                new Crop { NameEn = "Eggplant", NameTl = "Talong", Category = "Lowland Vegetable", BaselineMin = 20, BaselineMax = 140 },
                new Crop { NameEn = "Squash", NameTl = "Kalabasa", Category = "Lowland Vegetable", BaselineMin = 15, BaselineMax = 90 },
                new Crop { NameEn = "String Beans", NameTl = "Sitaw", Category = "Lowland Vegetable", BaselineMin = 25, BaselineMax = 130 },
                new Crop { NameEn = "Palay", NameTl = "Palay", Category = "Grain", BaselineMin = 15, BaselineMax = 40 }
            );
            await context.SaveChangesAsync();
        }

        var crops = await context.Crops.ToDictionaryAsync(c => c.NameEn);

        // 4. Seed Sample Regional Price Logs 
        if (!await context.PriceLogs.AnyAsync())
        {
            var now = DateTime.UtcNow;
            context.PriceLogs.AddRange(
                // Cabbage across CAR, Region III, Region IV-A, NCR
                new PriceLog { ProducerId = carFarmer.Id, CropId = crops["Cabbage"].Id, PricePerKg = 38, City = "La Trinidad", Region = "CAR", Status = "Active", CreatedAt = now.AddHours(-6) },
                new PriceLog { ProducerId = carFarmer.Id, CropId = crops["Cabbage"].Id, PricePerKg = 42, City = "Atok", Region = "CAR", Status = "Active", CreatedAt = now.AddHours(-4) },
                new PriceLog { ProducerId = carFarmer.Id, CropId = crops["Cabbage"].Id, PricePerKg = 46, City = "La Trinidad", Region = "CAR", Status = "Active", CreatedAt = now.AddHours(-2) },
                new PriceLog { ProducerId = r3Farmer.Id, CropId = crops["Cabbage"].Id, PricePerKg = 58, City = "San Jose City", Region = "Region III", Status = "Active", CreatedAt = now.AddHours(-5) },
                new PriceLog { ProducerId = r4aFarmer.Id, CropId = crops["Cabbage"].Id, PricePerKg = 64, City = "Tagaytay", Region = "Region IV-A", Status = "Active", CreatedAt = now.AddHours(-3) },
                new PriceLog { ProducerId = admin.Id, CropId = crops["Cabbage"].Id, PricePerKg = 88, City = "Manila", Region = "NCR", Status = "Active", CreatedAt = now.AddHours(-2) },
                new PriceLog { ProducerId = admin.Id, CropId = crops["Cabbage"].Id, PricePerKg = 95, City = "Quezon City", Region = "NCR", Status = "Active", CreatedAt = now.AddHours(-1) },
                // Sample Flagged Outlier (typo: 420 instead of 42) so Admin Outlier Queue has test data
                new PriceLog { ProducerId = carFarmer.Id, CropId = crops["Cabbage"].Id, PricePerKg = 420, City = "La Trinidad", Region = "CAR", IsFlaggedOutlier = true, Status = "Flagged", CreatedAt = now.AddHours(-1) },
                // Red Onion across Region III, Region IV-A, NCR
                new PriceLog { ProducerId = r3Farmer.Id, CropId = crops["Red Onion"].Id, PricePerKg = 85, City = "San Jose City", Region = "Region III", Status = "Active", CreatedAt = now.AddHours(-10) },
                new PriceLog { ProducerId = r3Farmer.Id, CropId = crops["Red Onion"].Id, PricePerKg = 92, City = "Bongabon", Region = "Region III", Status = "Active", CreatedAt = now.AddHours(-6) },
                new PriceLog { ProducerId = r3Farmer.Id, CropId = crops["Red Onion"].Id, PricePerKg = 98, City = "San Jose City", Region = "Region III", Status = "Active", CreatedAt = now.AddHours(-3) },
                new PriceLog { ProducerId = r4aFarmer.Id, CropId = crops["Red Onion"].Id, PricePerKg = 115, City = "Lipa City", Region = "Region IV-A", Status = "Active", CreatedAt = now.AddHours(-4) },
                new PriceLog { ProducerId = admin.Id, CropId = crops["Red Onion"].Id, PricePerKg = 145, City = "Manila", Region = "NCR", Status = "Active", CreatedAt = now.AddHours(-2) },
                // Tomato across CAR, Region IV-A, NCR
                new PriceLog { ProducerId = carFarmer.Id, CropId = crops["Tomato"].Id, PricePerKg = 35, City = "La Trinidad", Region = "CAR", Status = "Active", CreatedAt = now.AddHours(-8) },
                new PriceLog { ProducerId = r4aFarmer.Id, CropId = crops["Tomato"].Id, PricePerKg = 45, City = "Tagaytay", Region = "Region IV-A", Status = "Active", CreatedAt = now.AddHours(-5) },
                new PriceLog { ProducerId = r4aFarmer.Id, CropId = crops["Tomato"].Id, PricePerKg = 50, City = "Lucena City", Region = "Region IV-A", Status = "Active", CreatedAt = now.AddHours(-3) },
                new PriceLog { ProducerId = r4aFarmer.Id, CropId = crops["Tomato"].Id, PricePerKg = 55, City = "Tagaytay", Region = "Region IV-A", Status = "Active", CreatedAt = now.AddHours(-1) },
                new PriceLog { ProducerId = admin.Id, CropId = crops["Tomato"].Id, PricePerKg = 78, City = "Quezon City", Region = "NCR", Status = "Active", CreatedAt = now.AddHours(-2) }
            );
            await context.SaveChangesAsync();
        }

        // 5. Seed Sample Marketplace Harvest Listings
        if (!await context.HarvestListings.AnyAsync())
        {
            context.HarvestListings.AddRange(
                new HarvestListing
                {
                    ProducerId = carFarmer.Id,
                    CropId = crops["Cabbage"].Id,
                    Title = "Fresh Benguet Cabbage (Morning Harvest)",
                    Description = "Crisp highland cabbage direct from La Trinidad farm.",
                    PricePerKg = 42,
                    StockKg = 150,
                    City = "La Trinidad",
                    Region = "CAR",
                    FulfillmentType = "Both"
                },
                new HarvestListing
                {
                    ProducerId = r3Farmer.Id,
                    CropId = crops["Red Onion"].Id,
                    Title = "Nueva Ecija Red Onions (Wholesale Sacks)",
                    Description = "Cured red onions ready for pickup or regional delivery.",
                    PricePerKg = 90,
                    StockKg = 200,
                    City = "San Jose City",
                    Region = "Region III",
                    FulfillmentType = "Delivery"
                },
                new HarvestListing
                {
                    ProducerId = r4aFarmer.Id,
                    CropId = crops["Tomato"].Id,
                    Title = "Tagaytay Vine-Ripened Tomatoes",
                    Description = "Freshly picked highland tomatoes, minimum 5 kg.",
                    PricePerKg = 48,
                    StockKg = 80,
                    City = "Tagaytay",
                    Region = "Region IV-A",
                    FulfillmentType = "Pickup"
                }
            );
            await context.SaveChangesAsync();
        }

    }
    private static async Task<ApplicationUser> EnsureUserAsync(
       UserManager<ApplicationUser> userManager,
       ApplicationUser user,
       string password,
       string role)
    {
        var existing = await userManager.FindByEmailAsync(user.Email!);
        if (existing != null)
        {
            return existing;
        }
        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            var errors = string.Join(", ", result.Errors.Select(e => e.Description));
            throw new Exception($"Failed to seed user {user.Email}: {errors}");
        }
        await userManager.AddToRoleAsync(user, role);
        return user;
    }

}