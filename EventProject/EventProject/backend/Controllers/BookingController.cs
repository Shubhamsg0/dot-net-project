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
    [Authorize]
    public class BookingController : ControllerBase
    {
        private readonly AppDbContext _context;

        public BookingController(AppDbContext context)
        {
            _context = context;
        }

        [HttpPost]
        [Authorize(Roles = "Customer")]
        public async Task<ActionResult<BackendModels.Booking>> CreateBooking(BackendModels.Booking booking)
        {
            // Auto-fill customer info from token if not provided or just trust backend logic
            var userId = User.FindFirst(ClaimTypes.Name)?.Value;
            var userEmail = User.FindFirst(ClaimTypes.Email)?.Value;

             // Ensure booking is linked to customer if needed, 
             // for now we trust the client passed correct CustomerEmail or we override it:
             if (userEmail != null) 
             {
                 booking.CustomerEmail = userEmail;
             }

            booking.Status = "Pending Approval";
            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetBooking", new { id = booking.Id }, booking);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<BackendModels.Booking>> GetBooking(int id)
        {
            var booking = await _context.Bookings.FindAsync(id);
            if (booking == null) return NotFound();
            return booking;
        }

        [HttpGet("my-bookings")]
        [Authorize(Roles = "Customer,Vendor")]
        public async Task<ActionResult<IEnumerable<BackendModels.Booking>>> GetMyBookings()
        {
            var userEmail = User.FindFirst(ClaimTypes.Email)?.Value;
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

            if (userRole == "Vendor")
            {
                var vendorProfile = await _context.Vendors.FirstOrDefaultAsync(v => v.User != null && v.User.Email == userEmail);
                if (vendorProfile == null) return NotFound("Vendor Profile not found");
                
                return await _context.Bookings
                    .Include(b => b.Vendor)
                    .Where(b => b.VendorId == vendorProfile.Id)
                    .ToListAsync(); 
            }
            
                // Customer
                Console.WriteLine($"[DEBUG] Fetching bookings for Customer: {userEmail}");
                var bookings = await _context.Bookings
                    .Include(b => b.Vendor)
                    .Where(b => b.CustomerEmail == userEmail)
                    .ToListAsync();
                Console.WriteLine($"[DEBUG] Found {bookings.Count} bookings.");
                return bookings;
        }

        [HttpPut("{id}/status")]
        [Authorize(Roles = "Vendor,Admin")]
        public async Task<IActionResult> UpdateStatus(int id, [FromBody] string status)
        {
            var booking = await _context.Bookings.FindAsync(id);
            if (booking == null) return NotFound();

            booking.Status = status;
            await _context.SaveChangesAsync();
            return NoContent();
        }
    }
}
