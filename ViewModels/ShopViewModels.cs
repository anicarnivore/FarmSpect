using System.ComponentModel.DataAnnotations;
using FarmSpect.Models;

namespace FarmSpect.ViewModels;

public class ShopIndexViewModel
{
    public string? SelectedRegion { get; set; }
    public string? SearchQuery { get; set; }
    public string? CurrentUserId { get; set; }
    public bool CanSell { get; set; }
    public List<string> AvailableRegions { get; set; } = new() { "CAR", "Region III", "Region IV-A", "NCR" };
    public List<HarvestListing> Listings { get; set; } = new();
}

public class BuyListingViewModel
{
    public int ListingId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string CropName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string ProducerName { get; set; } = string.Empty;
    public string ProducerCity { get; set; } = string.Empty;
    public string ProducerRegion { get; set; } = string.Empty;
    public decimal PricePerKg { get; set; }
    public decimal AvailableStockKg { get; set; }
    public string AllowedFulfillment { get; set; } = "Both";

    [Required]
    [Range(0.5, 100000, ErrorMessage = "Quantity must be at least 0.5 kg.")]
    [Display(Name = "Quantity (kg)")]
    public decimal QuantityKg { get; set; } = 1;

    [Required]
    [Display(Name = "Fulfillment")]
    public string FulfillmentType { get; set; } = "Delivery";

    [Required]
    [Display(Name = "Payment Method")]
    public string PaymentMethod { get; set; } = "COD";

    [StringLength(250)]
    [Display(Name = "Delivery Address")]
    public string? DeliveryAddress { get; set; }

    [StringLength(100)]
    [Display(Name = "GCash Reference (if applicable)")]
    public string? PaymentReference { get; set; }

    [StringLength(300)]
    public string? Notes { get; set; }
}

public class HarvestListingFormViewModel
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Please select a crop.")]
    [Display(Name = "Crop")]
    public int CropId { get; set; }

    [Required, StringLength(120)]
    [Display(Name = "Listing Title")]
    public string Title { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Required, Range(0.01, 100000, ErrorMessage = "Price must be greater than ₱0.")]
    [Display(Name = "Price per kg (₱)")]
    public decimal PricePerKg { get; set; }

    [Required, Range(0, 1000000, ErrorMessage = "Stock cannot be negative.")]
    [Display(Name = "Available Stock (kg)")]
    public decimal StockKg { get; set; }

    [Required, StringLength(50)]
    public string Region { get; set; } = "CAR";

    [Required, StringLength(100)]
    public string City { get; set; } = "La Trinidad";

    [Required]
    [Display(Name = "Fulfillment Option")]
    public string FulfillmentType { get; set; } = "Both";

    public bool IsActive { get; set; } = true;
    public bool IsEdit => Id.HasValue;

    public List<Crop> Crops { get; set; } = new();
    public List<string> Regions { get; set; } = new() { "CAR", "Region III", "Region IV-A", "NCR" };
}

public class ShopOrdersViewModel
{
    public bool CanSell { get; set; }
    public List<Order> Purchases { get; set; } = new();
    public List<Order> IncomingSales { get; set; } = new();
}