using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventProject.Backend.Models
{
    public class Booking
    {
        public int Id { get; set; }

        [Required]
        [EmailAddress]
        [RegularExpression(@"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$", ErrorMessage = "Invalid email format.")]
        public string CustomerEmail { get; set; } = string.Empty;

        [Required]
        public string CustomerName { get; set; } = string.Empty;

        public int VendorId { get; set; }
        public VendorProfile? Vendor { get; set; }

        [Required]
        public string ServiceName { get; set; } = string.Empty;

        [Required]
        [Range(0, 10000000)]
        [Column(TypeName = "decimal(18, 2)")]
        public decimal Price { get; set; }

        [Required]
        public string Date { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending Approval";
    }
}
