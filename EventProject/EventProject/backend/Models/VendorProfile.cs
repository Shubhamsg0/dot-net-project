using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EventProject.Backend.Models
{
    public class VendorProfile
    {
        public int Id { get; set; }

        public int UserId { get; set; }
        public User? User { get; set; }

        [Required]
        [RegularExpression(@"^[a-zA-Z0-9\s&'-]+$", ErrorMessage = "Business Name contains invalid characters.")]
        public string BusinessName { get; set; } = string.Empty;

        [Required]
        public string Category { get; set; } = string.Empty;

        [Required]
        [Range(0, 10000000, ErrorMessage = "Price must be a positive value.")]
        [Column(TypeName = "decimal(18, 2)")]
        public decimal Price { get; set; }
        public double Rating { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public ICollection<VendorPortfolioImage> Portfolio { get; set; } = new List<VendorPortfolioImage>();
    }
}
