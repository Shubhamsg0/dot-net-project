using System.Security.Claims;
using EventProject.Backend.Data;
using BackendModels = EventProject.Backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventProject.Backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EventController : ControllerBase
    {
        private readonly AppDbContext _context;

        public EventController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<BackendModels.Event>>> GetEvents([FromQuery] string? location)
        {
            var query = _context.Events.Include(e => e.Applications).AsQueryable();
            
            if (!string.IsNullOrEmpty(location))
            {
                query = query.Where(e => e.Location == location);
            }

            return await query.ToListAsync();
        }

        [HttpGet("my-events")]
        [Authorize]
        public async Task<ActionResult<IEnumerable<BackendModels.Event>>> GetMyEvents()
        {
            try 
            {
                var userEmail = User.FindFirst(ClaimTypes.Email)?.Value;
                return await _context.Events.Include(e => e.Applications).Where(e => e.OwnerEmail == userEmail).ToListAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine("CRITICAL ERROR in GetMyEvents: " + ex.ToString());
                return StatusCode(500, ex.Message);
            }
        }

        public class ApplyRequest
        {
            public decimal Price { get; set; }
            public string ServiceCategory { get; set; } = string.Empty;
        }

        [HttpPost]
        [Authorize(Roles = "Customer,Admin")]
        public async Task<ActionResult<BackendModels.Event>> CreateEvent(BackendModels.Event eventItem)
        {
            var userEmail = User.FindFirst(ClaimTypes.Email)?.Value;
            if (userEmail != null) eventItem.OwnerEmail = userEmail;

            _context.Events.Add(eventItem);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetEvents", new { id = eventItem.Id }, eventItem);
        }

        [HttpPost("{id}/apply")]
        [Authorize(Roles = "Vendor")]
        public async Task<IActionResult> ApplyToEvent(int id, [FromBody] ApplyRequest request)
        {
            var eventItem = await _context.Events.Include(e => e.Applications).FirstOrDefaultAsync(e => e.Id == id);
            if (eventItem == null) return NotFound();

            var vendorEmail = User.FindFirst(ClaimTypes.Email)?.Value;

            // Quick fix: Fetch VendorProfile based on User Email (which is unique)
            var vendorProfile = await _context.Vendors.Include(v => v.User).FirstOrDefaultAsync(v => v.User != null && v.User.Email == vendorEmail);
            if (vendorProfile == null) return BadRequest("Vendor profile not found. Please create one first.");

            // Check if vendor has already applied FOR THIS SPECIFIC SERVICE to THIS EVENT
            if (eventItem.Applications.Any(a => a.VendorId == vendorProfile.Id && a.ServiceCategory == request.ServiceCategory))
                return BadRequest("You have already applied for this service in this event.");

            var application = new BackendModels.EventApplication
            {
                EventId = id,
                VendorId = vendorProfile.Id,
                VendorName = vendorProfile.BusinessName,
                VendorEmail = vendorProfile.User?.Email ?? "",
                Status = "Pending",
                Price = request.Price,
                ServiceCategory = request.ServiceCategory
            };

            _context.EventApplications.Add(application);
            await _context.SaveChangesAsync();

            return Ok(application);
        }

        [HttpPut("{id}/applications/{appId}/status")]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> UpdateApplicationStatus(int id, int appId, [FromBody] string status)
        {
            var eventItem = await _context.Events.FindAsync(id);
            if (eventItem == null) return NotFound();

            var userEmail = User.FindFirst(ClaimTypes.Email)?.Value;
            if (eventItem.OwnerEmail != userEmail) return Forbid();

            var application = await _context.EventApplications.FindAsync(appId);
            if (application == null) return NotFound();

            application.Status = status;

            // FIX: If status is Paid, create a Booking record automatically
            if (status == "Paid")
            {
                var newBooking = new BackendModels.Booking
                {
                    CustomerEmail = eventItem.OwnerEmail, // Event Owner is the Customer
                    CustomerName = "Customer", // Ideally fetch User.Name, but Email is key
                    VendorId = application.VendorId,
                    ServiceName = application.ServiceCategory, // Use the specific service applied for
                    Price = application.Price, // Use the quoted price
                    Date = eventItem.Date, // Use Event Date
                    Status = "Confirmed" // Paid implies confirmed
                };
                _context.Bookings.Add(newBooking);
            }

            await _context.SaveChangesAsync();
            return Ok(application);
        }
    }
}
