using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Stripe;
using Stripe.Checkout;
using MojeBeleške.Data;
using MojeBeleške.Models;

namespace MojeBeleške.Controllers
{
    [Authorize]
    public class CheckoutController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _configuration;

        public CheckoutController(ApplicationDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        private List<CartItem> GetCart()
        {
            var json = HttpContext.Session.GetString("Cart");
            return string.IsNullOrEmpty(json)
                ? new List<CartItem>()
                : JsonSerializer.Deserialize<List<CartItem>>(json) ?? new List<CartItem>();
        }

        //klikne na „Nastavi na plaćanje“ tj gleda da li u korpi uopšte ima beleški
        [HttpGet]
        public IActionResult Index()
        {
            var cart = GetCart();
            if (cart.Count == 0)
            {
                return RedirectToAction("Index", "Cart");
            }

            return View(new CheckoutViewModel());
        }

        // dugme plati kliknemo
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(CheckoutViewModel model)
        {
            var cart = GetCart();
            if (cart.Count == 0)
            {
                return RedirectToAction("Index", "Cart");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var secretKey = _configuration["Stripe:SecretKey"];
            if (string.IsNullOrWhiteSpace(secretKey))
            {
                ModelState.AddModelError(string.Empty, "Plaćanje još nije podešeno. Potrebno je uneti Stripe SecretKey u secrets.json.");
                return View(model);
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

            // 1. Čitanje popusta koji je unet u korpi
            var discountCode = HttpContext.Session.GetString("DiscountCode");
            var discountPercent = HttpContext.Session.GetInt32("DiscountPercentage") ?? 0;
            decimal subtotal = cart.Sum(i => i.Price);
            decimal discountAmount = discountPercent > 0 ? Math.Round(subtotal * discountPercent / 100m, 2) : 0m;
            decimal finalTotal = subtotal - discountAmount;

            // 2. Čuvanje porudžbine u bazi sa podacima o popustu
            var order = new Order
            {
                UserId = userId,
                Status = "Pending",
                FullName = model.FullName.Trim(),
                Total = finalTotal,
                DiscountCode = discountCode,
                DiscountPercentage = discountPercent,
                DiscountAmount = discountAmount,
                Items = cart.Select(i => new OrderItem
                {
                    NoteId = i.NoteId,
                    NoteTitle = i.Title,
                    UnitPrice = i.Price
                }).ToList()
            };

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            try
            {
                decimal multiplier = (100m - discountPercent) / 100m;

                // 3. Priprema stavki za Stripe sesiju sa uračunatim popustom
                var lineItems = order.Items.Select(i => new SessionLineItemOptions
                {
                    Quantity = 1,
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        Currency = "rsd",
                        UnitAmount = decimal.ToInt64(decimal.Round((i.UnitPrice * multiplier) * 100m, 0)),
                        ProductData = new SessionLineItemPriceDataProductDataOptions
                        {
                            Name = i.NoteTitle + (discountPercent > 0 ? $" (-{discountPercent}%)" : "")
                        }
                    }
                }).ToList();

                var options = new SessionCreateOptions
                {
                    Mode = "payment",
                    PaymentMethodTypes = new List<string> { "card" },
                    LineItems = lineItems,
                    ClientReferenceId = order.Id.ToString(),
                    SuccessUrl = Url.Action(nameof(Success), "Checkout", new { orderId = order.Id }, Request.Scheme) + "&session_id={CHECKOUT_SESSION_ID}",
                    CancelUrl = Url.Action(nameof(Cancel), "Checkout", new { orderId = order.Id }, Request.Scheme),
                    Metadata = new Dictionary<string, string> { ["orderId"] = order.Id.ToString() },
                    CustomerEmail = User.FindFirstValue(ClaimTypes.Email)
                };

                var client = new StripeClient(secretKey);
                var service = new SessionService(client);
                var session = await service.CreateAsync(options);

                order.StripeSessionId = session.Id;
                await _context.SaveChangesAsync();

                // Čistimo popust iz sesije 
                HttpContext.Session.Remove("DiscountCode");
                HttpContext.Session.Remove("DiscountPercentage");

                return Redirect(session.Url);
            }
            catch (StripeException ex)
            {
                _context.Orders.Remove(order);
                await _context.SaveChangesAsync();
                ModelState.AddModelError(string.Empty, "Greška pri povezivanju sa Stripe servisom: " + ex.Message);
                return View(model);
            }
        }

        
        [HttpGet]
        public async Task<IActionResult> Success(int orderId, string? session_id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var order = await _context.Orders
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId);

            if (order == null || string.IsNullOrEmpty(session_id) || order.StripeSessionId != session_id)
            {
                return NotFound();
            }

            // Označavamo porudžbinu kao plaćenu i praznimo korpu
            order.Status = "Paid";
            await _context.SaveChangesAsync();

            HttpContext.Session.Remove("Cart");

            return View(order);
        }

        
        [HttpGet]
        public async Task<IActionResult> Cancel(int orderId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var order = await _context.Orders
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }
    }
}
