namespace MojeBeleške.Models
{
    public class Download
    {
        public int Id { get; set; }
        public DateTime DownloadedAt { get; set; } = DateTime.Now;

        public int NoteId { get; set; }
        public Note? Note { get; set; }

        public string UserId { get; set; } = "";
        public ApplicationUser? User { get; set; }
    }
}
