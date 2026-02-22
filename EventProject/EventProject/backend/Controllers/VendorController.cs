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
    public class VendorController : ControllerBase
    {
        private readonly AppDbContext _context;

        public VendorController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<BackendModels.VendorProfile>>> GetVendors()
        {
            return await _context.Vendors.Include(v => v.User).Include(v => v.Portfolio).ToListAsync();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<BackendModels.VendorProfile>> GetVendor(int id)
        {
            var vendor = await _context.Vendors.Include(v => v.User).Include(v => v.Portfolio).FirstOrDefaultAsync(v => v.Id == id);

            if (vendor == null)
            {
                return NotFound();
            }

            return vendor;
        }

        [HttpPost]
        [Authorize(Roles = "Vendor,Admin")] 
        public async Task<ActionResult<BackendModels.VendorProfile>> CreateVendorProfile(BackendModels.VendorProfile vendorProfile)
        {
            var userIdStr = User.FindFirst(ClaimTypes.Name)?.Value;
            if (int.TryParse(userIdStr, out int userId))
            {
                vendorProfile.UserId = userId;
            }
            else
            {
                return Unauthorized("User ID not found in token");
            }

            // In a real app, maybe check if already exists
            if (await _context.Vendors.AnyAsync(v => v.UserId == userId))
            {
                return BadRequest("Vendor profile already exists for this user.");
            }

            _context.Vendors.Add(vendorProfile);
            await _context.SaveChangesAsync();

            return CreatedAtAction("GetVendor", new { id = vendorProfile.Id }, vendorProfile);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Vendor,Admin")]
        public async Task<IActionResult> UpdateVendorProfile(int id, BackendModels.VendorProfile vendorProfile)
        {
            var userEmail = User.FindFirst(ClaimTypes.Email)?.Value;
            var existingProfile = await _context.Vendors.Include(v => v.User).FirstOrDefaultAsync(v => v.Id == id);

            if (existingProfile == null) return NotFound();
            
            // Ensure the user owns this profile
            if (existingProfile.User?.Email != userEmail && !User.IsInRole("Admin")) 
                return Forbid();

            existingProfile.BusinessName = vendorProfile.BusinessName;
            existingProfile.Category = vendorProfile.Category;
            existingProfile.Price = vendorProfile.Price;
            existingProfile.ImageUrl = vendorProfile.ImageUrl;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        [HttpGet("my-profile")]
        [Authorize(Roles = "Vendor,Admin")]
        public async Task<ActionResult<BackendModels.VendorProfile>> GetMyProfile()
        {
            var userEmail = User.FindFirst(ClaimTypes.Email)?.Value;
            var vendorProfile = await _context.Vendors.Include(v => v.User).FirstOrDefaultAsync(v => v.User != null && v.User.Email == userEmail);

            if (vendorProfile == null)
            {
                return NotFound("Profile not found");
            }

            return vendorProfile;
        }

        [HttpPost("portfolio")]
        [Authorize(Roles = "Vendor,Admin")]
        public async Task<IActionResult> AddPortfolioImage([FromBody] BackendModels.VendorPortfolioImage imageModel)
        {
            var userEmail = User.FindFirst(ClaimTypes.Email)?.Value;
            var vendorProfile = await _context.Vendors.Include(v => v.User).FirstOrDefaultAsync(v => v.User != null && v.User.Email == userEmail);

            if (vendorProfile == null) return NotFound("Vendor profile not found");

            var newImage = new BackendModels.VendorPortfolioImage
            {
                VendorProfileId = vendorProfile.Id,
                ImageUrl = imageModel.ImageUrl
            };

            _context.VendorPortfolioImages.Add(newImage);
            await _context.SaveChangesAsync();

            return Ok(newImage);
        }

        [HttpDelete("portfolio/{imageId}")]
        [Authorize(Roles = "Vendor,Admin")]
        public async Task<IActionResult> RemovePortfolioImage(int imageId)
        {
            var userEmail = User.FindFirst(ClaimTypes.Email)?.Value;
            var vendorProfile = await _context.Vendors.Include(v => v.User).FirstOrDefaultAsync(v => v.User != null && v.User.Email == userEmail);

            if (vendorProfile == null) return NotFound("Vendor profile not found");

            var image = await _context.VendorPortfolioImages.FindAsync(imageId);
            if (image == null) return NotFound("Image not found");

            if (image.VendorProfileId != vendorProfile.Id && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            _context.VendorPortfolioImages.Remove(image);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
