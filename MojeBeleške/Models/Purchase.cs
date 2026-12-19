namespace MojeBeleške.Models
{
    public class Purchase
    {
        public int Id { get; set; }
        public decimal Price { get; set; }
        public DateTime PurchasedAt { get; set; } = DateTime.Now;

        public int NoteId { get; set; }
        public Note? Note { get; set; }

        public string UserId { get; set; } = "";
        public ApplicationUser? User { get; set; }
    }
}
