namespace MojeBeleške.Models
{
    public class CartItem
    {
        public int NoteId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string SubjectName { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string ImageUrl { get; set; } = "/images/notes/informatika.svg";
    }
}
