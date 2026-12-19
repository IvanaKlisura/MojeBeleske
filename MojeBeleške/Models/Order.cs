using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MojeBeleške.Models
{
    public class Order
    {
        public int Id { get; set; }

        [Required]
        [StringLength(450)]
        public string UserId { get; set; } = "";

        [Required]
        [StringLength(30)]
        public string Status { get; set; } = "Pending";
        [Required, StringLength(30)]
        public string FulfillmentStatus { get; set; } = "New";


        [StringLength(255)]
        public string? StripeSessionId { get; set; }

        [Required]
        [StringLength(120)]
        public string FullName { get; set; } = "";

        public decimal Total { get; set; }
        [StringLength(40)]
        public string? DiscountCode { get; set; }

        [Range(0, 90)]
        public int DiscountPercentage { get; set; }

        public decimal DiscountAmount { get; set; }

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

        public List<OrderItem> Items { get; set; } = new();
    }
}

