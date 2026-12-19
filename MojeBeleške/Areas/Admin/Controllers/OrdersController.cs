using MojeBeleške.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MojeBeleške.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class OrdersController : Controller
    {
        //faze porudzbine koje moze da ima
        private static readonly string[] FulfillmentStatuses =
            { "New", "Preparing", "Ready", "Shipped", "Delivered" };

        private readonly ApplicationDbContext _context;
        public OrdersController(ApplicationDbContext context) => _context = context;

        //pregled svih porudzbina
        public async Task<IActionResult> Index()
        {
            var orders = await _context.Orders.AsNoTracking()
                .OrderByDescending(o => o.CreatedAtUtc).ToListAsync();
            return View(orders);
        }

        //ko je porucio, da li je placeno ili pending i sl.

        public async Task<IActionResult> Details(int id)
        {
            var order = await _context.Orders.AsNoTracking().Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == id);
            return order == null ? NotFound() : View(order);
        }

        [HttpPost, ValidateAntiForgeryToken]

        //menja satus isporuke
        public async Task<IActionResult> UpdateFulfillment(int id, string fulfillmentStatus)
        {
            if (!FulfillmentStatuses.Contains(fulfillmentStatus)) return BadRequest();
            var order = await _context.Orders.FindAsync(id);
            if (order == null) return NotFound();

            if (order.Status != "Paid")
            {
                TempData["Error"] = "Može se obrađivati samo plaćena porudžbina.";
                return RedirectToAction(nameof(Details), new { id });
            }

            order.FulfillmentStatus = fulfillmentStatus;
            await _context.SaveChangesAsync();
            TempData["Success"] = "Status isporuke je izmenjen.";
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}

