using MojeBeleške.Data;
using MojeBeleške.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MojeBeleške.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context; //veza sa bazom tj prevodi C# upite u SQL upite i obrnuto

        public DashboardController(ApplicationDbContext context) => _context = context;

        public async Task<IActionResult> Index()
        {
            var model = new AdminDashboardViewModel
            {
                NotesCount = await _context.Notes.CountAsync(),
                FreeNotesCount = await _context.Notes.CountAsync(n => n.Price == 0), //Za svaku belešku n, proveri da li joj je cena jednaka nula
                PaidNotesCount = await _context.Notes.CountAsync(n => n.Price > 0),
                OrderCount = await _context.Orders.CountAsync(),
                PaidOrderCount = await _context.Orders.CountAsync(o => o.Status == "Paid"),
                PendingPaymentCount = await _context.Orders.CountAsync(o => o.Status == "Pending"),
                UserCount = await _context.Users.CountAsync()
            };
            return View(model);
        }
    }
}

