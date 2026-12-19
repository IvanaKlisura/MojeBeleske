using System.ComponentModel.DataAnnotations;

namespace MojeBeleške.Models
{
    public class Rating
    {
        public int Id { get; set; }

        [Range(1, 5)]
        public int Value { get; set; }
        [StringLength(1000)]
        public string? Comment { get; set; }

        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;


        public int NoteId { get; set; }
        public Note? Note { get; set; }

        public string UserId { get; set; } = "";
        public ApplicationUser? User { get; set; }
    }
}
