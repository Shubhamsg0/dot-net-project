using EventProject.Backend.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventProject.Backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class StatsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public StatsController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetStats()
        {
            var totalRevenue = await _context.Bookings.Where(b => b.Status == "Paid").SumAsync(b => b.Price);
            var totalEvents = await _context.Events.CountAsync();
            var activeBookings = await _context.Bookings.CountAsync(b => b.Status == "Accepted" || b.Status == "Paid");
            var pendingApprovals = await _context.EventApplications.CountAsync(a => a.Status == "Pending");

            return Ok(new
            {
                totalRevenue,
                totalEvents,
                activeBookings,
                pendingApprovals
            });
        }
        [HttpGet("vendor-stats")]
        [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Vendor")]
        public async Task<IActionResult> GetVendorStats()
        {
            var userEmail = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
            var vendor = await _context.Vendors.FirstOrDefaultAsync(v => v.User != null && v.User.Email == userEmail);

            if (vendor == null) 
            {
                // Return empty stats if profile not created yet
                return Ok(new { totalEarnings = 0, activeJobs = 0, pendingRequests = 0 });
            }

            var vendorBookings = _context.Bookings.Where(b => b.VendorId == vendor.Id);

            var totalEarnings = await vendorBookings.Where(b => b.Status == "Paid" || b.Status == "Completed").SumAsync(b => b.Price);
            var activeJobs = await vendorBookings.CountAsync(b => b.Status == "Accepted" || b.Status == "Approved");
            var pendingRequests = await vendorBookings.CountAsync(b => b.Status == "Pending Approval");

            return Ok(new
            {
                totalEarnings,
                activeJobs,
                pendingRequests
            });
        }
    }
}
