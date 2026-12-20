using System.ComponentModel.DataAnnotations;

namespace FarmSpect.ViewModels
{
    public class PriceBoardViewModel
    {
        public string? SelectedRegion { get; set; }
        public string Language { get; set; } = "EN";
        public List<string> AvailableRegions { get; set; } = ["CAR", "Region III", "Region IV-A", "NCR"];
        public List<PriceLogItemViewModel> Logs { get; set; } = new();
    }

    public class PriceLogItemViewModel
    {
        public string CropNameEn { get; set; } = string.Empty;
        public string CropNameTl { get; set; } = string.Empty;
        public decimal PricePerKg { get; set; }
        public string City { get; set; } = string.Empty;
        public string Region { get; set; } = string.Empty;
        public string ProducerName { get; set; } = string.Empty;
        public bool IsVerified { get; set; }
    }

    public class CreatePriceLogViewModel
    {
        [Required(ErrorMessage = "Please select a crop.")]
        [Display(Name = "Crop")]
        public int CropId { get; set; }

        [Required(ErrorMessage = "Please enter a price per kg.")]
        [Range(0.01, 100000, ErrorMessage = "Price must be between ₱0.01 and ₱100,000.")]
        [Display(Name = "Price per kg (₱)")]
        public decimal PricePerKg { get; set; }

        [Required]
        [Display(Name = "Region")]
        public string Region { get; set; } = "CAR";

        [Required]
        [Display(Name = "City / Municipality")]
        public string City { get; set; } = "La Trinidad";

        public List<CropOptionViewModel> Crops { get; set; } = new();
        public List<string> AvailableRegions { get; set; } = new();
        public Dictionary<string, List<string>> CitiesByRegion { get; set; } = new();
    }

    public class MyLogItemViewModel
    {
        public int Id { get; set; }
        public int CropId { get; set; }
        public string CropNameEn { get; set; } = string.Empty;
        public string CropNameTl { get; set; } = string.Empty;
        public decimal PricePerKg { get; set; }
        public string City { get; set; } = string.Empty;
        public string Region { get; set; } = string.Empty;
        public string Status { get; set; } = "Active";
        public bool IsFlaggedOutlier { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? UpdatedAtUtc { get; set; }
        public bool CanModify { get; set; }
        public double HoursRemaining { get; set; }
    }

    public class EditPriceLogViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Please select a crop.")]
        [Display(Name = "Crop")]
        public int CropId { get; set; }

        [Required(ErrorMessage = "Please enter a price per kg.")]
        [Range(0.01, 100000, ErrorMessage = "Price must be between ₱0.01 and ₱100,000.")]
        [Display(Name = "Price per kg (₱)")]
        public decimal PricePerKg { get; set; }

        [Required]
        [Display(Name = "Region")]
        public string Region { get; set; } = "CAR";

        [Required]
        [Display(Name = "City / Municipality")]
        public string City { get; set; } = "La Trinidad";

        public DateTime CreatedAtUtc { get; set; }
        public List<CropOptionViewModel> Crops { get; set; } = new();
        public List<string> AvailableRegions { get; set; } = new();
        public Dictionary<string, List<string>> CitiesByRegion { get; set; } = new();
    }
}