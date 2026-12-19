using MojeBeleške.Models;


using Microsoft.AspNetCore.Identity;

namespace MojeBeleške.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; } = "";
        public string? Faculty { get; set; }
        public string? AboutMe { get; set; }
    }
}

