using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MojeBeleške.Models
{
    public class NotesIndexViewModel
    {
        public List<Note> Notes { get; set; } = new();

        public Dictionary<int, double> AverageRatings { get; set; } = new();
        public Dictionary<int, int> RatingCounts { get; set; } = new();

        // Filteri
        public string? Search { get; set; }
        public int? SubjectId { get; set; }
        public string? PriceFilter { get; set; } = "all"; // all, free, paid
        public bool OnlyWithExercises { get; set; }
        public string? SortBy { get; set; } = "newest";   // newest, price_asc, price_desc, title

        public List<SelectListItem> SubjectList { get; set; } = new();

        // Paginacija
        public int CurrentPage { get; set; } = 1;
        public int PageSize { get; set; } = 6;
        public int TotalItems { get; set; }

        public int TotalPages => (int)Math.Ceiling((double)TotalItems / PageSize);
        public bool HasPreviousPage => CurrentPage > 1;
        public bool HasNextPage => CurrentPage < TotalPages;
    }
}

