using System;
using System.ComponentModel.DataAnnotations;

namespace MojeBeleške.Models
{
    public class Coupon
    {
        public int Id { get; set; }

        [Required]
        [StringLength(40)]
        public string Code { get; set; } = "";

        [Range(1, 90)]
        public int Percentage { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime? ExpiresAtUtc { get; set; }
    }
}
