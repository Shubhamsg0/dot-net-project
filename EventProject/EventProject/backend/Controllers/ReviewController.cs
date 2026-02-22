using System.Security.Claims;
using EventProject.Backend.Data;
using EventProject.Backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventProject.Backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ReviewController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ReviewController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("my-reviews")]
        [Authorize]
        public async Task<ActionResult<IEnumerable<Review>>> GetMyReviews()
        {
            var userIdStr = User.FindFirst(ClaimTypes.Name)?.Value;
            if (!int.TryParse(userIdStr, out int userId)) return Unauthorized();

            return await _context.Reviews
                .Where(r => r.CustomerId == userId)
                .OrderByDescending(r => r.Date)
                .ToListAsync();
        }

        [HttpPost]
        [Authorize(Roles = "Customer")]
        public async Task<ActionResult<Review>> PostReview(Review review)
        {
            var userIdStr = User.FindFirst(ClaimTypes.Name)?.Value;
            var userName = User.FindFirst(ClaimTypes.GivenName)?.Value ?? "Customer"; // Or fetch user

            if (!int.TryParse(userIdStr, out int userId)) return Unauthorized();
            
            // Validate Vendor exists
            if (!await _context.Vendors.AnyAsync(v => v.Id == review.VendorId))
                return BadRequest("Vendor not found");

            review.CustomerId = userId;
            review.CustomerName = userName; // Ideally fetch from DB if claim is missing
            review.Date = DateTime.UtcNow;

            _context.Reviews.Add(review);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetMyReviews), new { id = review.Id }, review);
        }

        [HttpGet("vendor/{vendorId}")]
        public async Task<ActionResult<IEnumerable<Review>>> GetVendorReviews(int vendorId)
        {
            return await _context.Reviews
                .Where(r => r.VendorId == vendorId)
                .OrderByDescending(r => r.Date)
                .ToListAsync();
        }
    }
}
