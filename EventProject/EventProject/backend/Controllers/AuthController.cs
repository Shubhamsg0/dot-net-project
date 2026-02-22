using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EventProject.Backend.Data;
using BackendModels = EventProject.Backend.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Authorization;
using System.Linq;
using System.Collections.Generic;

namespace EventProject.Backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly EventProject.Backend.Services.IEmailService _emailService;

        public AuthController(AppDbContext context, IConfiguration configuration, EventProject.Backend.Services.IEmailService emailService)
        {
            _context = context;
            _configuration = configuration;
            _emailService = emailService;
        }

        [HttpPost("register")]
        [AllowAnonymous]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            Console.WriteLine($"Register attempt: Username={request.Username}, Email={request.Email}, Role={string.Join(",", request.Role ?? new List<string>())}, Location={request.Location}");

            if (string.IsNullOrEmpty(request.Email)) return BadRequest(new { message = "Email is required" });
            if (string.IsNullOrEmpty(request.Password)) return BadRequest(new { message = "Password is required" });

            if (await _context.Users.AnyAsync(u => u.Email == request.Email))
            {
                return BadRequest(new { message = "User with this email already exists" });
            }

            // Frontend sends 'username', backend model uses 'Name'
            string userName = !string.IsNullOrEmpty(request.Username) ? request.Username : (request.Name ?? "User");
            
            // Handle Role as array from frontend
            string rawRole = request.Role != null && request.Role.Any() ? request.Role.First() : "Customer";
            string normalizedRole = System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(rawRole.ToLower());

            var user = new BackendModels.User
            {
                Name = userName,
                Email = request.Email,
                Role = normalizedRole,
                PasswordHash = request.Password,
                Location = request.Location ?? ""
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            // GENERATE AND SEND OTP (Instead of just welcome email)
            string otpCode = new Random().Next(100000, 999999).ToString();
            var otpRecord = new BackendModels.OtpRecord
            {
                Email = user.Email,
                Code = otpCode,
                ExpiryTime = DateTime.UtcNow.AddMinutes(10)
            };
            _context.OtpRecords.Add(otpRecord);
            await _context.SaveChangesAsync();

            string otpSubject = "Verification Code - Plannex Events";
            string otpBody = $@"
                <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 20px; border: 1px solid #e0e0e0; border-radius: 10px;'>
                    <h2 style='color: #0d6efd;'>Verify Your Email</h2>
                    <p style='font-size: 16px;'>Welcome to Plannex! Use the code below to verify your account:</p>
                    <div style='margin: 20px 0; padding: 20px; background-color: #f8f9fa; text-align: center; border-radius: 5px;'>
                        <span style='font-size: 32px; font-weight: bold; letter-spacing: 5px; color: #333;'>{otpCode}</span>
                    </div>
                </div>";

            await _emailService.SendEmailAsync(user.Email, otpSubject, otpBody);

            if (normalizedRole == "Vendor")
            {
                var vendorProfile = new BackendModels.VendorProfile
                {
                    UserId = user.Id,
                    BusinessName = user.Name,
                    Category = "General", // Default
                    Price = 0,
                    ImageUrl = "",
                    Description = "New Vendor",
                    Location = request.Location ?? "Unknown"
                };
                _context.Vendors.Add(vendorProfile);
                await _context.SaveChangesAsync();
            }

            // Send Welcome Email
            string welcomeSubject = "Welcome to Plannex Events!";
            string welcomeBody = $@"
                <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 20px; border: 1px solid #e0e0e0; border-radius: 10px;'>
                    <h2 style='color: #0d6efd;'>Hello {user.Name},</h2>
                    <p style='font-size: 16px; line-height: 1.5;'>Welcome to <strong>Plannex Events</strong>! We're thrilled to have you join our community.</p>
                    <p style='font-size: 16px; line-height: 1.5;'>Whether you're planning your dream wedding or looking to grow your event business, we're here to help you every step of the way.</p>
                    <div style='margin-top: 30px; padding: 15px; background-color: #f8f9fa; border-radius: 5px;'>
                        <p style='margin: 0;'><strong>Login Email:</strong> {user.Email}</p>
                        <p style='margin: 0;'><strong>Role:</strong> {user.Role}</p>
                    </div>
                    <p style='margin-top: 30px; font-size: 14px; color: #6c757d;'>Happy planning!<br>The Plannex Team</p>
                </div>";

            await _emailService.SendEmailAsync(user.Email, welcomeSubject, welcomeBody);

            return Ok(new { message = "User registered successfully" });
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginRequest loginRequest)
        {
            // Use Username if sent, otherwise use Email
            string emailOrUsername = !string.IsNullOrEmpty(loginRequest.Username) ? loginRequest.Username : (loginRequest.Email ?? "");

            var user = await _context.Users.SingleOrDefaultAsync(u => 
                (u.Email == emailOrUsername || u.Name == emailOrUsername) && 
                u.PasswordHash == loginRequest.Password);

            if (user == null)
                return Unauthorized(new { message = "Invalid credentials" });

            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.ASCII.GetBytes(_configuration["Jwt:Key"] ?? "super_secret_key_that_is_long_enough_12345");
            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new Claim[]
                {
                    new Claim(ClaimTypes.Name, user.Id.ToString()),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(ClaimTypes.Role, user.Role)
                }),
                Expires = DateTime.UtcNow.AddDays(7),
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
            };
            var token = tokenHandler.CreateToken(tokenDescriptor);
            var tokenString = tokenHandler.WriteToken(token);

            return Ok(new
            {
                Token = tokenString,
                User = new { user.Id, user.Name, user.Email, user.Role, user.Location }
            });
        }

        [HttpPost("verify-otp")]
        [AllowAnonymous]
        public async Task<IActionResult> VerifyOtp([FromBody] OtpVerificationRequest request)
        {
            var otpRecord = await _context.OtpRecords
                .Where(o => o.Email == request.Email && o.Code == request.Otp && !o.IsUsed && o.ExpiryTime > DateTime.UtcNow)
                .OrderByDescending(o => o.CreatedAt)
                .FirstOrDefaultAsync();

            if (otpRecord == null)
            {
                return BadRequest(new { message = "Invalid or expired OTP" });
            }

            otpRecord.IsUsed = true;
            await _context.SaveChangesAsync();
            
            // Optionally send welcome email now that they are verified
            return Ok(new { success = true, message = "OTP verified successfully" });
        }

        [HttpPost("resend-otp")]
        [AllowAnonymous]
        public async Task<IActionResult> ResendOtp([FromBody] ResendOtpRequest request)
        {
            string otpCode = new Random().Next(100000, 999999).ToString();
            var otpRecord = new BackendModels.OtpRecord
            {
                Email = request.Email,
                Code = otpCode,
                ExpiryTime = DateTime.UtcNow.AddMinutes(10)
            };
            _context.OtpRecords.Add(otpRecord);
            await _context.SaveChangesAsync();

            await _emailService.SendEmailAsync(request.Email, "Your New Verification Code", $"Your new code is: {otpCode}");

            return Ok(new { message = "OTP resent successfully" });
        }
    }

    public class OtpVerificationRequest
    {
        public string Email { get; set; } = "";
        public string Otp { get; set; } = ""; // Frontend uses 'otp' in context
    }

    public class ResendOtpRequest
    {
        public string Email { get; set; } = "";
    }

    public class LoginRequest
    {
        public string? Email { get; set; }
        
        // Frontend sends 'username'
        public string? Username { get; set; }
        
        [Required]
        public string Password { get; set; } = string.Empty;
    }

    public class RegisterRequest
    {
        public string? Name { get; set; }
        public string? Username { get; set; }
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public List<string>? Role { get; set; }
        public string? Location { get; set; }
    }
}
