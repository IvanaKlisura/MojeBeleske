namespace MojeBeleške.Models
{
    public class AdminDashboardViewModel
    {
        public int NotesCount { get; set; }
        public int FreeNotesCount { get; set; }
        public int PaidNotesCount { get; set; }
        public int OrderCount { get; set; }
        public int PaidOrderCount { get; set; }
        public int PendingPaymentCount { get; set; }
        public int UserCount { get; set; }
    }
}
