using System.ComponentModel.DataAnnotations;

namespace MojeBeleške.Models
{
    public class CheckoutViewModel
    {
        [Required(ErrorMessage = "Unesite ime i prezime.")]
        [StringLength(120, MinimumLength = 2, ErrorMessage = "Ime i prezime mora imati najmanje 2 karaktera.")]
        [Display(Name = "Ime i prezime")]
        public string FullName { get; set; } = "";
    }
}

