using System.ComponentModel.DataAnnotations;

namespace EventProject.Backend.Models
{
    public class EventApplication
    {
        public int Id { get; set; }

        public int EventId { get; set; }
       

        public int VendorId { get; set; }
       

        public string VendorName { get; set; } = string.Empty;
        public string VendorEmail { get; set; } = string.Empty;

        public string Status { get; set; } = "Pending"; // Pending, Approved, Rejected
        public decimal Price { get; set; }
        public string ServiceCategory { get; set; } = string.Empty;
        public DateTime AppliedDate { get; set; } = DateTime.UtcNow;
        
        // Navigation properties
        public Event? Event { get; set; }
    }
}
