namespace MojeBeleške.Models
{
    public class AdminUserRowViewModel
    {
        public string Id { get; set; } = "";
        public string Email { get; set; } = "";
        public string FullName { get; set; } = "";
        public bool EmailConfirmed { get; set; }
        public bool IsAdmin { get; set; }
    }
}

