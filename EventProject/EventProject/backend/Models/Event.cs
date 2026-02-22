using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace EventProject.Backend.Models
{
    public class Event
    {
        public int Id { get; set; }

        [Required]
        [RegularExpression(@"^[a-zA-Z0-9\s&'-]+$", ErrorMessage = "Title contains invalid characters.")]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Date { get; set; } = string.Empty;

        [Required]
        public string Location { get; set; } = string.Empty;

        [Required]
        public string Description { get; set; } = string.Empty;

        [Required]
        public string Category { get; set; } = string.Empty; // e.g., Wedding, Corporate

        public string OwnerEmail { get; set; } = string.Empty; // Customer who created it

        public string Status { get; set; } = "Upcoming"; // Upcoming, Completed


        
        public List<string> RequiredServices { get; set; } = new List<string>();

        public ICollection<EventApplication> Applications { get; set; } = new List<EventApplication>();
    }
}
