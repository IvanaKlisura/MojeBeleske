using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MojeBeleške.Data;
using MojeBeleške.Models;

namespace MojeBeleške.Controllers
{
    public class NotesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public NotesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Notes (sa filterima, pretragom i paginacijom)
        public async Task<IActionResult> Index(
            string? search,
            int? subjectId,
            string? priceFilter = "all",
            bool onlyWithExercises = false,
            string? sortBy = "newest",
            int page = 1)
        {
            var query = _context.Notes
                .Include(n => n.Subject)
                .Include(n => n.User)
                .AsNoTracking()
                .AsQueryable();

            // 1. Pretraga po nazivu ili opisu
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim().ToLower();
                query = query.Where(n => n.Title.ToLower().Contains(term) ||
                                         (n.Description != null && n.Description.ToLower().Contains(term)));
            }

            // 2. Filter po predmetu
            if (subjectId.HasValue && subjectId.Value > 0)
            {
                query = query.Where(n => n.SubjectId == subjectId.Value);
            }

            // 3. Filter po ceni
            if (priceFilter == "free")
            {
                query = query.Where(n => n.Price == 0);
            }
            else if (priceFilter == "paid")
            {
                query = query.Where(n => n.Price > 0);
            }

            // 4. Filter za praktične zadatke
            if (onlyWithExercises)
            {
                query = query.Where(n => n.HasPracticalExercises);
            }

            // 5. Sortiranje
            query = sortBy switch
            {
                "price_asc" => query.OrderBy(n => n.Price).ThenByDescending(n => n.CreatedAt),
                "price_desc" => query.OrderByDescending(n => n.Price).ThenByDescending(n => n.CreatedAt),
                "title" => query.OrderBy(n => n.Title),
                _ => query.OrderByDescending(n => n.CreatedAt)
            };

            // 6. Paginacija (6 po strani)
            const int pageSize = 6;
            var totalItems = await query.CountAsync();
            var totalPages = (int)Math.Ceiling((double)totalItems / pageSize);

            if (page < 1) page = 1;
            if (totalPages > 0 && page > totalPages) page = totalPages;

            var notes = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            // 7. Prosečne ocene
            var noteIds = notes.Select(n => n.Id).ToList();
            var ratingsData = await _context.Ratings
                .Where(r => noteIds.Contains(r.NoteId))
                .GroupBy(r => r.NoteId)
                .Select(g => new
                {
                    NoteId = g.Key,
                    Average = g.Average(r => (double)r.Value),
                    Count = g.Count()
                })
                .ToListAsync();

            var avgRatings = ratingsData.ToDictionary(r => r.NoteId, r => Math.Round(r.Average, 1));
            var ratingCounts = ratingsData.ToDictionary(r => r.NoteId, r => r.Count);

            // 8. Lista predmeta za dropdown meni
            var subjects = await _context.Subjects
                .OrderBy(s => s.Name)
                .Select(s => new SelectListItem
                {
                    Value = s.Id.ToString(),
                    Text = s.Name,
                    Selected = (subjectId.HasValue && s.Id == subjectId.Value)
                })
                .ToListAsync();

            subjects.Insert(0, new SelectListItem { Value = "", Text = "— Svi predmeti —" });

            var viewModel = new NotesIndexViewModel
            {
                Notes = notes,
                AverageRatings = avgRatings,
                RatingCounts = ratingCounts,
                Search = search,
                SubjectId = subjectId,
                PriceFilter = priceFilter,
                OnlyWithExercises = onlyWithExercises,
                SortBy = sortBy,
                SubjectList = subjects,
                CurrentPage = page,
                PageSize = pageSize,
                TotalItems = totalItems
            };

            return View(viewModel);
        }

        // GET: /Notes/Details/5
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

        // POST: /Notes/AddRating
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

        // GET: /Notes/Rated - Posebna kartica/stranica za ocenjene beleške
        public async Task<IActionResult> Rated()
        {
            var ratedNotes = await _context.Notes
                .Include(n => n.Subject)
                .Include(n => n.Ratings)
                    .ThenInclude(r => r.User)
                .Where(n => n.Ratings.Any())
                .ToListAsync();

            var sortedNotes = ratedNotes
                .OrderByDescending(n => n.Ratings.Average(r => r.Value))
                .ThenByDescending(n => n.Ratings.Count)
                .ToList();

            return View(sortedNotes);
        }
    }
}
