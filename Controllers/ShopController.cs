using FarmSpect.Data;
using FarmSpect.Models;
using FarmSpect.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FarmSpect.Controllers;

public class ShopController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public ShopController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET: /Shop
    [HttpGet]
    public async Task<IActionResult> Index(string? region, string? search)
    {
        var query = _context.HarvestListings
            .Include(h => h.Crop)
            .Include(h => h.Producer)
            .Where(h => h.IsActive && h.StockKg > 0);

        if (!string.IsNullOrWhiteSpace(region))
        {
            query = query.Where(h => h.Region == region);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(h =>
                (h.Title != null && h.Title.ToLower().Contains(term)) ||
                (h.Crop != null && (h.Crop.NameEn.ToLower().Contains(term) || h.Crop.NameTl.ToLower().Contains(term))) ||
                h.City.ToLower().Contains(term));
        }

        var user = User.Identity?.IsAuthenticated == true
            ? await _userManager.GetUserAsync(User)
            : null;

        var vm = new ShopIndexViewModel
        {
            SelectedRegion = region,
            SearchQuery = search,
            CurrentUserId = user?.Id,
            CanSell = User.IsInRole("Admin") || User.IsInRole("Producer"),
            Listings = await query.OrderByDescending(h => h.CreatedAt).ToListAsync()
        };

        return View(vm);
    }

    // GET: /Shop/Buy/5
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Buy(int id)
    {
        var listing = await _context.HarvestListings
            .Include(h => h.Crop)
            .Include(h => h.Producer)
            .FirstOrDefaultAsync(h => h.Id == id && h.IsActive);

        if (listing == null) return NotFound();

        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        if (listing.ProducerId == user.Id)
        {
            TempData["Warning"] = "You cannot buy your own listing.";
            return RedirectToAction(nameof(Index));
        }

        if (listing.StockKg <= 0)
        {
            TempData["Warning"] = "This listing is currently out of stock.";
            return RedirectToAction(nameof(Index));
        }

        var defaultFulfillment = listing.FulfillmentType == "Pickup" ? "Pickup" : "Delivery";
        var vm = new BuyListingViewModel
        {
            ListingId = listing.Id,
            Title = listing.Title ?? listing.Crop?.NameEn ?? "Harvest Listing",
            CropName = listing.Crop?.NameEn ?? "Crop",
            Description = listing.Description,
            ProducerName = listing.Producer?.FullName ?? "Producer",
            ProducerCity = listing.City,
            ProducerRegion = listing.Region,
            PricePerKg = listing.PricePerKg,
            AvailableStockKg = listing.StockKg,
            AllowedFulfillment = listing.FulfillmentType,
            FulfillmentType = defaultFulfillment,
            QuantityKg = Math.Min(1m, listing.StockKg),
            DeliveryAddress = $"{user.City}, {user.Region}"
        };

        return View(vm);
    }

    // POST: /Shop/Buy
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Buy(BuyListingViewModel model)
    {
        var listing = await _context.HarvestListings
            .Include(h => h.Crop)
            .Include(h => h.Producer)
            .FirstOrDefaultAsync(h => h.Id == model.ListingId && h.IsActive);

        if (listing == null) return NotFound();

        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        if (listing.ProducerId == user.Id)
        {
            TempData["Error"] = "You cannot buy your own listing.";
            return RedirectToAction(nameof(Index));
        }

        // Re-populate read-only display fields in case we return the view on validation error
        model.Title = listing.Title ?? listing.Crop?.NameEn ?? "Harvest Listing";
        model.CropName = listing.Crop?.NameEn ?? "Crop";
        model.Description = listing.Description;
        model.ProducerName = listing.Producer?.FullName ?? "Producer";
        model.ProducerCity = listing.City;
        model.ProducerRegion = listing.Region;
        model.PricePerKg = listing.PricePerKg;
        model.AvailableStockKg = listing.StockKg;
        model.AllowedFulfillment = listing.FulfillmentType;

        if (model.QuantityKg > listing.StockKg)
        {
            ModelState.AddModelError(nameof(model.QuantityKg), $"Only {listing.StockKg:0.##} kg is currently available.");
        }

        if (model.FulfillmentType == "Delivery" && string.IsNullOrWhiteSpace(model.DeliveryAddress))
        {
            ModelState.AddModelError(nameof(model.DeliveryAddress), "Please enter a delivery address.");
        }

        if (listing.FulfillmentType != "Both" && model.FulfillmentType != listing.FulfillmentType)
        {
            model.FulfillmentType = listing.FulfillmentType;
        }

        if (!ModelState.IsValid) return View(model);

        var order = new Order
        {
            BuyerId = user.Id,
            ProducerId = listing.ProducerId,
            TotalAmount = model.QuantityKg * listing.PricePerKg,
            PaymentMethod = model.PaymentMethod,
            PaymentReference = model.PaymentMethod == "GCashMock" ? model.PaymentReference?.Trim() : null,
            FulfillmentType = model.FulfillmentType,
            DeliveryAddress = model.FulfillmentType == "Delivery" ? model.DeliveryAddress?.Trim() : null,
            Notes = model.Notes?.Trim(),
            Status = "Pending",
            CreatedAt = DateTime.UtcNow,
            OrderItems = new List<OrderItem>
            {
                new OrderItem
                {
                    HarvestListingId = listing.Id,
                    QuantityKg = model.QuantityKg,
                    UnitPrice = listing.PricePerKg
                }
            }
        };

        listing.StockKg -= model.QuantityKg;
        if (listing.StockKg <= 0)
        {
            listing.StockKg = 0;
            listing.IsActive = false;
        }
        listing.UpdatedAt = DateTime.UtcNow;

        _context.Orders.Add(order);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"Order #{order.Id} placed! Total: ₱{order.TotalAmount:N2}.";
        return RedirectToAction(nameof(Orders));
    }

    // GET: /Shop/MyListings
    [Authorize(Roles = "Producer,Admin")]
    [HttpGet]
    public async Task<IActionResult> MyListings()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var isAdmin = User.IsInRole("Admin");
        var query = _context.HarvestListings
            .Include(h => h.Crop)
            .Include(h => h.Producer)
            .AsQueryable();

        if (!isAdmin)
        {
            query = query.Where(h => h.ProducerId == user.Id);
        }

        ViewBag.IsVerified = isAdmin || user.VerificationStatus == "Verified";
        var listings = await query.OrderByDescending(h => h.CreatedAt).ToListAsync();
        return View(listings);
    }

    // GET: /Shop/Create
    [Authorize(Roles = "Producer,Admin")]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        if (!User.IsInRole("Admin") && user.VerificationStatus != "Verified")
        {
            TempData["Warning"] = "Your producer account must be verified by an Admin before posting harvest listings.";
            return RedirectToAction(nameof(MyListings));
        }

        var vm = new HarvestListingFormViewModel
        {
            Region = string.IsNullOrWhiteSpace(user.Region) ? "CAR" : user.Region,
            City = string.IsNullOrWhiteSpace(user.City) ? "La Trinidad" : user.City,
            Crops = await _context.Crops.OrderBy(c => c.NameEn).ToListAsync()
        };

        return View("ListingForm", vm);
    }

    // POST: /Shop/Create
    [Authorize(Roles = "Producer,Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(HarvestListingFormViewModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        if (!User.IsInRole("Admin") && user.VerificationStatus != "Verified")
        {
            TempData["Warning"] = "Your producer account must be verified before posting listings.";
            return RedirectToAction(nameof(MyListings));
        }

        if (!ModelState.IsValid)
        {
            model.Crops = await _context.Crops.OrderBy(c => c.NameEn).ToListAsync();
            return View("ListingForm", model);
        }

        var listing = new HarvestListing
        {
            ProducerId = user.Id,
            CropId = model.CropId,
            Title = model.Title.Trim(),
            Description = model.Description?.Trim(),
            PricePerKg = model.PricePerKg,
            StockKg = model.StockKg,
            Region = model.Region,
            City = model.City.Trim(),
            FulfillmentType = model.FulfillmentType,
            IsActive = model.StockKg > 0 && model.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        _context.HarvestListings.Add(listing);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Harvest listing posted to the Shop!";
        return RedirectToAction(nameof(MyListings));
    }

    // GET: /Shop/Edit/5
    [Authorize(Roles = "Producer,Admin")]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var listing = await _context.HarvestListings.FindAsync(id);
        if (listing == null) return NotFound();

        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();
        if (!User.IsInRole("Admin") && listing.ProducerId != user.Id) return Forbid();

        var vm = new HarvestListingFormViewModel
        {
            Id = listing.Id,
            CropId = listing.CropId,
            Title = listing.Title ?? string.Empty,
            Description = listing.Description,
            PricePerKg = listing.PricePerKg,
            StockKg = listing.StockKg,
            Region = listing.Region,
            City = listing.City,
            FulfillmentType = listing.FulfillmentType,
            IsActive = listing.IsActive,
            Crops = await _context.Crops.OrderBy(c => c.NameEn).ToListAsync()
        };

        return View("ListingForm", vm);
    }

    // POST: /Shop/Edit/5
    [Authorize(Roles = "Producer,Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, HarvestListingFormViewModel model)
    {
        var listing = await _context.HarvestListings.FindAsync(id);
        if (listing == null) return NotFound();

        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();
        if (!User.IsInRole("Admin") && listing.ProducerId != user.Id) return Forbid();

        if (!ModelState.IsValid)
        {
            model.Id = id;
            model.Crops = await _context.Crops.OrderBy(c => c.NameEn).ToListAsync();
            return View("ListingForm", model);
        }

        listing.CropId = model.CropId;
        listing.Title = model.Title.Trim();
        listing.Description = model.Description?.Trim();
        listing.PricePerKg = model.PricePerKg;
        listing.StockKg = model.StockKg;
        listing.Region = model.Region;
        listing.City = model.City.Trim();
        listing.FulfillmentType = model.FulfillmentType;
        listing.IsActive = model.StockKg > 0 && model.IsActive;
        listing.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        TempData["Success"] = "Listing updated.";
        return RedirectToAction(nameof(MyListings));
    }

    // POST: /Shop/ToggleListing
    [Authorize(Roles = "Producer,Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleListing(int id)
    {
        var listing = await _context.HarvestListings.FindAsync(id);
        if (listing == null) return NotFound();

        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();
        if (!User.IsInRole("Admin") && listing.ProducerId != user.Id) return Forbid();

        listing.IsActive = !listing.IsActive;
        listing.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        TempData["Success"] = listing.IsActive ? "Listing is now active." : "Listing paused.";
        return RedirectToAction(nameof(MyListings));
    }

    // GET: /Shop/Orders
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Orders()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var canSell = User.IsInRole("Producer") || User.IsInRole("Admin");

        var purchases = await _context.Orders
            .Include(o => o.Producer)
            .Include(o => o.OrderItems).ThenInclude(oi => oi.HarvestListing).ThenInclude(h => h!.Crop)
            .Where(o => o.BuyerId == user.Id)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

        var sales = canSell
            ? await _context.Orders
                .Include(o => o.Buyer)
                .Include(o => o.OrderItems).ThenInclude(oi => oi.HarvestListing).ThenInclude(h => h!.Crop)
                .Where(o => User.IsInRole("Admin") || o.ProducerId == user.Id)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync()
            : new List<Order>();

        return View(new ShopOrdersViewModel
        {
            CanSell = canSell,
            Purchases = purchases,
            IncomingSales = sales
        });
    }

    // POST: /Shop/CancelOrder
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelOrder(int orderId)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var order = await _context.Orders
            .Include(o => o.OrderItems).ThenInclude(oi => oi.HarvestListing)
            .FirstOrDefaultAsync(o => o.Id == orderId);

        if (order == null) return NotFound();
        if (order.BuyerId != user.Id && !User.IsInRole("Admin")) return Forbid();

        if (order.Status != "Pending")
        {
            TempData["Warning"] = "Only Pending orders can be cancelled.";
            return RedirectToAction(nameof(Orders));
        }

        order.Status = "Cancelled";
        order.UpdatedAt = DateTime.UtcNow;

        foreach (var item in order.OrderItems)
        {
            if (item.HarvestListing != null)
            {
                item.HarvestListing.StockKg += item.QuantityKg;
                item.HarvestListing.IsActive = true;
                item.HarvestListing.UpdatedAt = DateTime.UtcNow;
            }
        }

        await _context.SaveChangesAsync();
        TempData["Success"] = $"Order #{order.Id} cancelled and stock restored.";
        return RedirectToAction(nameof(Orders));
    }

    // POST: /Shop/UpdateOrderStatus
    [Authorize(Roles = "Producer,Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateOrderStatus(int orderId, string status)
    {
        var allowed = new[] { "Confirmed", "Ready", "Completed", "Cancelled" };
        if (!allowed.Contains(status)) return BadRequest();

        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();

        var order = await _context.Orders
            .Include(o => o.OrderItems).ThenInclude(oi => oi.HarvestListing)
            .FirstOrDefaultAsync(o => o.Id == orderId);

        if (order == null) return NotFound();
        if (!User.IsInRole("Admin") && order.ProducerId != user.Id) return Forbid();

        if (order.Status == "Cancelled" || order.Status == "Completed")
        {
            TempData["Warning"] = "This order is already finalized.";
            return RedirectToAction(nameof(Orders));
        }

        order.Status = status;
        order.UpdatedAt = DateTime.UtcNow;

        if (status == "Cancelled")
        {
            foreach (var item in order.OrderItems)
            {
                if (item.HarvestListing != null)
                {
                    item.HarvestListing.StockKg += item.QuantityKg;
                    item.HarvestListing.IsActive = true;
                    item.HarvestListing.UpdatedAt = DateTime.UtcNow;
                }
            }
        }

        await _context.SaveChangesAsync();
        TempData["Success"] = $"Order #{order.Id} marked as {status}.";
        return RedirectToAction(nameof(Orders));
    }
}