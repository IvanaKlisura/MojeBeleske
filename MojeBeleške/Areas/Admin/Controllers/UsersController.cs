using MojeBeleške.Data;
using MojeBeleške.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MojeBeleške.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class UsersController : Controller
    {
        //nudi gotove metode  IsInRoleAsync, AddToRoleAsync i RemoveFromRoleAsync
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public UsersController(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager)
        {
            _userManager = userManager;
            _roleManager = roleManager;
        }

        //Učitava ulogovane studente iz baze poređane po email adresi
        public async Task<IActionResult> Index()
        {
            var users = await _userManager.Users.OrderBy(u => u.Email).ToListAsync();
            var rows = new List<AdminUserRowViewModel>();
            foreach (var user in users)
            {
                rows.Add(new AdminUserRowViewModel
                {
                    Id = user.Id,
                    Email = user.Email ?? "(bez email adrese)",
                    FullName = user.FullName ?? user.UserName ?? "",
                    EmailConfirmed = user.EmailConfirmed,
                    IsAdmin = await _userManager.IsInRoleAsync(user, "Admin")
                });
            }
            return View(rows);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SetAdmin(string id, bool makeAdmin)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null) return NotFound();
            if (!await _roleManager.RoleExistsAsync("Admin")) return StatusCode(500);

            //ako je make admin false uklanja se admin tj uloga admina mu se oduzima
            var isAdmin = await _userManager.IsInRoleAsync(user, "Admin");
            if (makeAdmin && !isAdmin)
                await _userManager.AddToRoleAsync(user, "Admin");

            if (!makeAdmin && isAdmin)
            {
                if (user.Id == _userManager.GetUserId(User))
                {
                    TempData["Error"] = "Ne možete ukloniti sopstvenu Admin ulogu.";
                    return RedirectToAction(nameof(Index));
                }

                var admins = await _userManager.GetUsersInRoleAsync("Admin");
                if (admins.Count <= 1)
                {
                    TempData["Error"] = "Sistem mora da zadrži bar jednog administratora.";
                    return RedirectToAction(nameof(Index));
                }
                await _userManager.RemoveFromRoleAsync(user, "Admin");
            }

            TempData["Success"] = "Uloga korisnika je izmenjena.";
            return RedirectToAction(nameof(Index));
        }
    }
}

