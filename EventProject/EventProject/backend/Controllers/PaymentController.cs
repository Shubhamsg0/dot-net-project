using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EventProject.Backend.Data;
using EventProject.Backend.Models;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace EventProject.Backend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PaymentController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly AppDbContext _context;
        private readonly EventProject.Backend.Services.IEmailService _emailService;

        public PaymentController(IConfiguration configuration, AppDbContext context, EventProject.Backend.Services.IEmailService emailService)
        {
            _configuration = configuration;
            _context = context;
            _emailService = emailService;
        }

        [HttpPost("create-order")]
        [Authorize]
        public async Task<IActionResult> CreateOrder([FromBody] PaymentOrderRequest request)
        {
            try
            {
                string key = _configuration["Razorpay:KeyId"] ?? "rzp_test_YOUR_KEY_HERE";
                string secret = _configuration["Razorpay:KeySecret"] ?? "YOUR_SECRET_HERE";

                Razorpay.Api.RazorpayClient client = new Razorpay.Api.RazorpayClient(key, secret);

                Dictionary<string, object> options = new Dictionary<string, object>();
                options.Add("amount", request.Amount * 100); // Amount in paise
                options.Add("receipt", "order_rcptid_" + System.DateTime.Now.Ticks);
                options.Add("currency", "INR");
                options.Add("payment_capture", 1); // Auto capture

                Razorpay.Api.Order order = client.Order.Create(options);
                string orderId = order["id"].ToString();

                var payment = new Payment
                {
                    OrderId = orderId,
                    Amount = request.Amount,
                    Currency = "INR",
                    Status = "Created",
                    UserEmail = User.FindFirst(ClaimTypes.Email)?.Value,
                    EventId = request.EventId,
                    VendorId = request.VendorId,
                    ApplicationId = request.ApplicationId
                };

                _context.Payments.Add(payment);
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    orderId = orderId,
                    currency = "INR",
                    amount = request.Amount,
                    key = key
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error creating order: {ex.Message}");
            }
        }

        [HttpGet("key")]
        public IActionResult GetKey()
        {
            return Ok(new { key = _configuration["Razorpay:KeyId"] ?? "rzp_test_YOUR_KEY_HERE" });
        }

        [HttpPost("verify")]
        [Authorize]
        public async Task<IActionResult> VerifyPayment([FromBody] PaymentVerificationRequest request)
        {
            try
            {
                string secret = _configuration["Razorpay:KeySecret"] ?? "YOUR_SECRET_HERE";
                
                string payload = request.razorpay_order_id + "|" + request.razorpay_payment_id;
                string generatedSignature = "";

                using (var hmac = new System.Security.Cryptography.HMACSHA256(System.Text.Encoding.ASCII.GetBytes(secret)))
                {
                    var hash = hmac.ComputeHash(System.Text.Encoding.ASCII.GetBytes(payload));
                    generatedSignature = BitConverter.ToString(hash).Replace("-", "").ToLower();
                }

                if (generatedSignature == request.razorpay_signature)
                {
                    var payment = await _context.Payments.FirstOrDefaultAsync(p => p.OrderId == request.razorpay_order_id);
                    if (payment != null)
                    {
                        payment.PaymentId = request.razorpay_payment_id;
                        payment.Signature = request.razorpay_signature;
                        payment.Status = "Paid";

                        // Update Application Status and/or Create Booking
                        if (payment.ApplicationId.HasValue)
                        {
                            var application = await _context.EventApplications.FindAsync(payment.ApplicationId.Value);
                            if (application != null)
                            {
                                var eventItem = await _context.Events.FindAsync(payment.EventId ?? application.EventId);
                                
                                // Determine status based on amount paid vs total price
                                string targetStatus = "PAID";
                                
                                // Robust check: If amount paid is less than the quoted price, it's an advance payment
                                if (payment.Amount < application.Price)
                                {
                                    targetStatus = "ADVANCE_PAID";
                                }
                                
                                application.Status = targetStatus;
                                
                                // Create/Update Booking Status
                                var existingBooking = await _context.Bookings.FirstOrDefaultAsync(b => b.VendorId == application.VendorId && b.CustomerEmail == payment.UserEmail && b.ServiceName == application.ServiceCategory);
                                
                                if (existingBooking == null)
                                {
                                    var newBooking = new Booking
                                    {
                                        CustomerEmail = payment.UserEmail ?? "",
                                        CustomerName = User.FindFirst(ClaimTypes.Name)?.Value ?? "Customer",
                                        VendorId = application.VendorId,
                                        ServiceName = application.ServiceCategory,
                                        Price = application.Price,
                                        Date = eventItem?.Date ?? DateTime.Now.ToString("yyyy-MM-dd"),
                                        Status = targetStatus
                                    };
                                    _context.Bookings.Add(newBooking);
                                }
                                else
                                {
                                    existingBooking.Status = targetStatus;
                                }

                                await _context.SaveChangesAsync();

                                // Send Payment Confirmation Email
                                string subject = $"Payment Confirmation: {request.razorpay_order_id}";
                                string body = $@"
                                    <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 20px; border: 1px solid #e0e0e0; border-radius: 10px;'>
                                        <h2 style='color: #198754;'>Payment Successful!</h2>
                                        <p style='font-size: 16px;'>Dear Customer,</p>
                                        <p style='font-size: 16px;'>Your payment for order <strong>{payment.OrderId}</strong> has been successfully verified.</p>
                                        <div style='margin-top: 20px; padding: 15px; background-color: #f8f9fa; border-radius: 5px;'>
                                            <p style='margin: 0;'><strong>Transaction ID:</strong> {payment.PaymentId}</p>
                                            <p style='margin: 0;'><strong>Amount Paid:</strong> {payment.Currency} {payment.Amount}</p>
                                            <p style='margin: 0;'><strong>Status:</strong> {targetStatus}</p>
                                        </div>
                                        <p style='margin-top: 30px; font-size: 14px; color: #6c757d;'>Thank you for choosing Plannex Events!<br>The Plannex Team</p>
                                    </div>";

                                await _emailService.SendEmailAsync(payment.UserEmail, subject, body);
                            }
                        }
                    }

                    return Ok(new { success = true, message = "Payment verified successfully", payment });
                }
                else
                {
                    return BadRequest(new { success = false, message = "Invalid signature" });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error verifying payment: {ex.Message}");
            }
        }

        [HttpPost("update-status")]
        [Authorize]
        public async Task<IActionResult> UpdateStatus([FromBody] UpdatePaymentStatusRequest request)
        {
            var payment = await _context.Payments.FirstOrDefaultAsync(p => p.OrderId == request.OrderId);
            if (payment == null) return NotFound("Payment order not found");

            payment.Status = request.Status;
            if (request.PaymentId != null) payment.PaymentId = request.PaymentId;
            
            await _context.SaveChangesAsync();
            return Ok(payment);
        }

        [HttpGet("my-payments")]
        [Authorize]
        public async Task<IActionResult> GetMyPayments()
        {
            var userEmail = User.FindFirst(ClaimTypes.Email)?.Value;
            var payments = await _context.Payments
                .Where(p => p.UserEmail == userEmail && p.Status == "Paid")
                .OrderByDescending(p => p.Timestamp)
                .ToListAsync();

            // Enrich with Event and Vendor info manually if navigation properties are missing
            var enrichedPayments = new List<object>();
            foreach (var p in payments)
            {
                var eventItem = p.EventId.HasValue ? await _context.Events.FindAsync(p.EventId.Value) : null;
                var vendor = p.VendorId.HasValue ? await _context.Vendors.FindAsync(p.VendorId.Value) : null;
                
                enrichedPayments.Add(new {
                    p.OrderId,
                    p.PaymentId,
                    p.Amount,
                    p.Currency,
                    p.Status,
                    p.Timestamp,
                    Event = eventItem != null ? new { eventItem.Title, eventItem.Date, eventItem.Location } : null,
                    Vendor = vendor != null ? new { vendor.BusinessName } : null
                });
            }

            return Ok(enrichedPayments);
        }
    }

    public class PaymentOrderRequest
    {
        public decimal Amount { get; set; }
        public int? EventId { get; set; }
        public int? VendorId { get; set; }
        public int? ApplicationId { get; set; }
    }

    public class PaymentVerificationRequest
    {
        public string razorpay_order_id { get; set; } = "";
        public string razorpay_payment_id { get; set; } = "";
        public string razorpay_signature { get; set; } = "";
    }
    
    public class UpdatePaymentStatusRequest
    {
        public string OrderId { get; set; } = "";
        public string? PaymentId { get; set; }
        public string Status { get; set; } = "";
    }
}
