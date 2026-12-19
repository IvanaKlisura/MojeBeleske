namespace MojeBeleške.Models
{
    public class Report
    {
        public int Id { get; set; }
        public string Reason { get; set; } = "";
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public bool IsResolved { get; set; }

        public int NoteId { get; set; }
        public Note? Note { get; set; }

        public string UserId { get; set; } = "";
        public ApplicationUser? User { get; set; }
    }
}

