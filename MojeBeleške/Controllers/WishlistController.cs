using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MojeBeleške.Data;
using MojeBeleške.Models;

namespace MojeBeleške.Controllers
{
    [Authorize]
    public class WishlistController : Controller
    {
        private readonly ApplicationDbContext _context;

        public WishlistController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Wishlist
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var items = await _context.WishlistItems
                .Where(w => w.UserId == userId)
                .Include(w => w.Note)
                    .ThenInclude(n => n!.Subject)
                .OrderByDescending(w => w.CreatedAtUtc)
                .ToListAsync();

            return View(items);
        }

        // POST: /Wishlist/Toggle
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Toggle(int noteId, string? returnUrl)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var existing = await _context.WishlistItems
                .FirstOrDefaultAsync(w => w.UserId == userId && w.NoteId == noteId);

            if (existing != null)
            {
                _context.WishlistItems.Remove(existing);
                TempData["Message"] = "Beleška je uklonjena iz liste želja.";
            }
            else
            {
                _context.WishlistItems.Add(new WishlistItem
                {
                    UserId = userId,
                    NoteId = noteId,
                    CreatedAtUtc = DateTime.UtcNow
                });
                TempData["Message"] = "Beleška je dodata u listu želja!";
            }

            await _context.SaveChangesAsync();

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: /Wishlist/Remove
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int noteId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var item = await _context.WishlistItems
                .FirstOrDefaultAsync(w => w.UserId == userId && w.NoteId == noteId);

            if (item != null)
            {
                _context.WishlistItems.Remove(item);
                await _context.SaveChangesAsync();
                TempData["Message"] = "Beleška je uklonjena iz liste želja.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
  

