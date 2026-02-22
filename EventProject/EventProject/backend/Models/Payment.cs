using System;
using System.ComponentModel.DataAnnotations;

namespace EventProject.Backend.Models
{
    public class Payment
    {
        public int Id { get; set; }
        public string OrderId { get; set; } = string.Empty;
        public string? PaymentId { get; set; }
        public string? Signature { get; set; }
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "INR";
        public string Status { get; set; } = "Pending"; // Created, Paid, Failed
        public string? UserEmail { get; set; }
        public int? EventId { get; set; }
        public int? VendorId { get; set; }
        public int? ApplicationId { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}
