using MojeBeleške.Data;
using MojeBeleške.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace MojeBeleške.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class NotesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public NotesController(ApplicationDbContext context) => _context = context;

        //citanje beleski-read
        public async Task<IActionResult> Index()
        {
            var notes = await _context.Notes
                .Include(n => n.Subject)
                .Include(n => n.User)
                .AsNoTracking()
                .OrderBy(n => n.Title)
                .ToListAsync();
            return View(notes);
        }
 
        public async Task<IActionResult> Create()
        {
            ViewBag.Subjects = new SelectList(await _context.Subjects.OrderBy(s => s.Name).ToListAsync(), "Id", "Name");
            ViewBag.Users = new SelectList(await _context.Users.OrderBy(u => u.Email).ToListAsync(), "Id", "Email");
            return View(new Note());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Note note)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Subjects = new SelectList(await _context.Subjects.OrderBy(s => s.Name).ToListAsync(), "Id", "Name", note.SubjectId);
                ViewBag.Users = new SelectList(await _context.Users.OrderBy(u => u.Email).ToListAsync(), "Id", "Email", note.UserId);
                return View(note);
            }

            _context.Notes.Add(note);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Beleška je uspešno dodata.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var note = await _context.Notes.FindAsync(id);
            if (note == null) return NotFound();

            ViewBag.Subjects = new SelectList(await _context.Subjects.OrderBy(s => s.Name).ToListAsync(), "Id", "Name", note.SubjectId);
            ViewBag.Users = new SelectList(await _context.Users.OrderBy(u => u.Email).ToListAsync(), "Id", "Email", note.UserId);
            return View(note);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Note input)
        {
            if (!ModelState.IsValid)
            {
                input.Id = id;
                ViewBag.Subjects = new SelectList(await _context.Subjects.OrderBy(s => s.Name).ToListAsync(), "Id", "Name", input.SubjectId);
                ViewBag.Users = new SelectList(await _context.Users.OrderBy(u => u.Email).ToListAsync(), "Id", "Email", input.UserId);
                return View(input);
            }

            var note = await _context.Notes.FindAsync(id);
            if (note == null) return NotFound();

            note.Title = input.Title;
            note.Description = input.Description;
            note.Price = input.Price;
            note.SubjectId = input.SubjectId;
            note.UserId = input.UserId;

            await _context.SaveChangesAsync();
            TempData["Success"] = "Beleška je uspešno izmenjena.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Delete(int id)
        {
            var note = await _context.Notes
                .Include(n => n.Subject)
                .Include(n => n.User)
                .AsNoTracking()
                .FirstOrDefaultAsync(n => n.Id == id);
            return note == null ? NotFound() : View(note);
        }

        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var note = await _context.Notes.FindAsync(id);
            if (note == null) return NotFound();

            _context.Notes.Remove(note);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Beleška je uspešno obrisana.";
            return RedirectToAction(nameof(Index));
        }

        //npr. predmet,autor,sve ocene,prosecna ocena i sl.
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var note = await _context.Notes
                .Include(n => n.Subject)
                .Include(n => n.User)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (note == null) return NotFound();

            var ratings = await _context.Ratings
                .Include(r => r.User)
                .Where(r => r.NoteId == id)
                .OrderByDescending(r => r.CreatedAtUtc)
                .ToListAsync();

            double avg = ratings.Any() ? Math.Round(ratings.Average(r => (double)r.Value), 1) : 0.0;

            ViewBag.Average = avg;
            ViewBag.AverageRating = avg;
            ViewBag.RatingCount = ratings.Count;
            ViewBag.Ratings = ratings;

            return View(note);
        }
        
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddRating(int noteId, int value, string? comment)
        {
            if (value < 1 || value > 5)
            {
                return RedirectToAction(nameof(Details), new { id = noteId });
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            
            var existing = await _context.Ratings
                .FirstOrDefaultAsync(r => r.NoteId == noteId && r.UserId == userId);

            if (existing != null)
            {
                existing.Value = value;
                existing.Comment = comment;
                existing.CreatedAtUtc = DateTime.UtcNow;
            }
            else
            {
                var rating = new Rating
                {
                    NoteId = noteId,
                    UserId = userId,
                    Value = value,
                    Comment = comment,
                    CreatedAtUtc = DateTime.UtcNow
                };
                _context.Ratings.Add(rating);
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Hvala! Tvoja ocena i recenzija su uspešno sačuvane.";

            return RedirectToAction(nameof(Details), new { id = noteId });
        }



    }
}

