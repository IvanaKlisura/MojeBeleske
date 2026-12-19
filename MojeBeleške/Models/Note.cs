using System.ComponentModel.DataAnnotations;

namespace MojeBeleške.Models
{
    public class Note
    {
        public ICollection<Rating> Ratings { get; set; } = new List<Rating>();

        [StringLength(300)]
        public string ImageUrl { get; set; } = "/images/notes/informatika.svg";

        public bool HasPracticalExercises { get; set; }

        [StringLength(4000)]
        public string? PracticalExercises { get; set; }

        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string? Description { get; set; }
        public decimal Price { get; set; }          // 0 = besplatno
        public string? FilePath { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public int SubjectId { get; set; }
        public Subject? Subject { get; set; }

        public string UserId { get; set; } = "";
        public ApplicationUser? User { get; set; }
    }
}

