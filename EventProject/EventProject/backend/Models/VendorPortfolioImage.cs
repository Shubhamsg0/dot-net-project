using System.Text.Json.Serialization;

namespace EventProject.Backend.Models
{
    public class VendorPortfolioImage
    {
        public int Id { get; set; }

        public int VendorProfileId { get; set; }
        [JsonIgnore]
        public VendorProfile? VendorProfile { get; set; }

        public string ImageUrl { get; set; } = string.Empty;
    }
}
