namespace FarmSpect.ViewModels
{
    public class PendingProducerItemViewModel
    {
        public string UserId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string MobileNumber { get; set; } = string.Empty;
        public string City{ get; set; } = string.Empty;
        public string Region { get; set; } = string.Empty;
        public string ValidIdPath { get; set; } = string.Empty;
    }

    public class AdminPriceLogItemViewModel
    {
        public int Id { get; set; }
        public string CropName { get; set; } = string.Empty;
        public decimal PricePerKg { get; set; }
        public string City { get; set; } = string.Empty;
        public string Region { get; set; } = string.Empty;
        public string ProducerName { get; set; } = string.Empty;
        public bool IsFlaggedOutlier { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
    public class AdminDashboardViewModel
    {
        public List<PendingProducerItemViewModel> PendingProducers { get; set; } = new();
        public List<AdminPriceLogItemViewModel> PriceLogs { get; set; } = new();
    }
}
