using System;
using System.ComponentModel.DataAnnotations;

namespace MojeBeleške.Models
{
    public class WishlistItem
    {
        public int Id { get; set; }

        [Required]
        public int NoteId { get; set; }

        public Note? Note { get; set; }

        [Required]
        [StringLength(450)]
        public string UserId { get; set; } = "";

        public ApplicationUser? User { get; set; }

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    }
}
