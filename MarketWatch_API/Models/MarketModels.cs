using System.ComponentModel.DataAnnotations;

namespace MarketWatch_API.Models
{
    public class VendorSubmit
    {
        public int StallId { get; set; } = 1;
        public string ProductName { get; set; } = "";
        public string Category { get; set; } = "";
        public decimal Price { get; set; }
    }

    public class ReportSubmit
    {
        public string ProductName { get; set; } = "";
        public string StallName { get; set; } = "";
        public decimal DisplayedPrice { get; set; }
        public decimal ObservedPrice { get; set; }
        public string? DateObserved { get; set; }
        public string? TimeObserved { get; set; }
        public string ReportType { get; set; } = "";
        public string? Evidence { get; set; }
    }

    public class LoginSubmit
    {
        public string Username { get; set; } = "";
        public string Password { get; set; } = "";
    }

    public class AdminAddCeiling
    {
        public string ProductName { get; set; } = "";
        public string Category { get; set; } = "";
        public decimal PriceCeiling { get; set; }
    }

}
