using System.ComponentModel.DataAnnotations;

namespace MojeBeleške.Models
{
    public class OrderItem
    {
        public int Id { get; set; }

        public int OrderId { get; set; }

        public Order? Order { get; set; }

        public int NoteId { get; set; }

        [Required]
        [StringLength(200)]
        public string NoteTitle { get; set; } = "";

        public decimal UnitPrice { get; set; }
    }
}

