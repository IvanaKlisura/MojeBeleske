using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MojeBeleške.Data;
using MojeBeleške.Models;

namespace MojeBeleške.Controllers
{
    //ako nije ulogovan,sistem ga salje na login
    [Authorize]
    public class CartController : Controller
    {
        private readonly ApplicationDbContext _context;
        private const string CartKey = "Cart";
        private const string CouponCodeKey = "DiscountCode";
        private const string CouponPercentKey = "DiscountPercentage";

        public CartController(ApplicationDbContext context)
        {
            _context = context;
        }
        //SESIJA
        //SaveCart pretvara listu artikala u tekst i čuva je u sesiji
        //, a GetCart čita taj  tekst i salje ga nazad u C# listu stavki.

        private List<CartItem> GetCart()
        {
            var cartJson = HttpContext.Session.GetString(CartKey);
            if (string.IsNullOrEmpty(cartJson))
            {
                return new List<CartItem>();
            }
            return JsonSerializer.Deserialize<List<CartItem>>(cartJson) ?? new List<CartItem>();
        }

        private void SaveCart(List<CartItem> cart)
        {
            HttpContext.Session.SetString(CartKey, JsonSerializer.Serialize(cart));
        }

        //kad klinem na korpu ikonicu u meniju
        public IActionResult Index()
        {
            ViewBag.DiscountCode = HttpContext.Session.GetString(CouponCodeKey);
            ViewBag.DiscountPercentage = HttpContext.Session.GetInt32(CouponPercentKey) ?? 0;
            return View(GetCart());
        }

       
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int noteId)
        {
            var note = await _context.Notes
                .Include(n => n.Subject)
                .AsNoTracking()
                .FirstOrDefaultAsync(n => n.Id == noteId);

            if (note == null) return NotFound();

            if (note.Price == 0)
            {
                TempData["Error"] = "Ova beleška je besplatna i ne ide u korpu.";
                return RedirectToAction(nameof(Index));
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (note.UserId == userId)
            {
                TempData["Error"] = "Ne možeš kupiti svoju belešku.";
                return RedirectToAction(nameof(Index));
            }

            var cart = GetCart();

            if (cart.Any(x => x.NoteId == noteId))
            {
                TempData["Error"] = "Ova beleška je već u korpi.";
                return RedirectToAction(nameof(Index));
            }

            cart.Add(new CartItem
            {
                NoteId = note.Id,
                Title = note.Title,
                SubjectName = note.Subject?.Name ?? "",
                Price = note.Price,
                ImageUrl = string.IsNullOrEmpty(note.ImageUrl) ? "/images/notes/informatika.svg" : note.ImageUrl
            });

            SaveCart(cart);
            TempData["Success"] = "Beleška je dodata u korpu!";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Remove(int noteId)
        {
            var cart = GetCart();
            cart.RemoveAll(x => x.NoteId == noteId);
            SaveCart(cart);

            if (cart.Count == 0)
            {
                HttpContext.Session.Remove(CouponCodeKey);
                HttpContext.Session.Remove(CouponPercentKey);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]

        //clear skroz isprazni korpu
        public IActionResult Clear()
        {
            SaveCart(new List<CartItem>());
            HttpContext.Session.Remove(CouponCodeKey);
            HttpContext.Session.Remove(CouponPercentKey);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApplyCoupon(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                TempData["CouponError"] = "Unesi kod za popust.";
                return RedirectToAction(nameof(Index));
            }

            var cleanCode = code.Trim().ToUpper();

            var coupon = await _context.Coupons
                .FirstOrDefaultAsync(c => c.Code == cleanCode && c.IsActive && (c.ExpiresAtUtc == null || c.ExpiresAtUtc > DateTime.UtcNow));



            if (coupon == null)
            {
                TempData["CouponError"] = "Nevažeći ili istekao kod za popust. Pokušaj STUDENT10 ili PRVI20.";
                return RedirectToAction(nameof(Index));
            }

            HttpContext.Session.SetString(CouponCodeKey, coupon.Code);
            HttpContext.Session.SetInt32(CouponPercentKey, coupon.Percentage);

            TempData["CouponSuccess"] = $"Uspešno primenjen kupon {coupon.Code} (-{coupon.Percentage}%)!";
            return RedirectToAction(nameof(Index));
        }

       
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RemoveCoupon()
        {
            HttpContext.Session.Remove(CouponCodeKey);
            HttpContext.Session.Remove(CouponPercentKey);
            TempData["Success"] = "Kod za popust je uklonjen.";
            return RedirectToAction(nameof(Index));
        }
    }
}
