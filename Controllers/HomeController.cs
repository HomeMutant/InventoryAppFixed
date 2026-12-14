using InventoryApp.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryApp.Controllers
{
    [Authorize(Roles = "User")]
    public class HomeController : Controller
    {
        private readonly AppDbContext _db;

        public HomeController(AppDbContext db) => _db = db;

        public async Task<IActionResult> Index(string? search, int? minRating)
        {
            var query = _db.Products
                .Include(p => p.Category)
                .Include(p => p.Reviews)
                .AsQueryable();

            // Search by product name or category
            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(p =>
                    p.Name.Contains(search) ||
                    p.Category.Name.Contains(search));
            }

            // Filter by average rating
           if (minRating.HasValue && minRating.Value >= 1 && minRating.Value <= 5)
            {
                query = query.Where(p =>
                    p.Reviews.Any() &&
                    Math.Round(p.Reviews.Average(r => (double)r.Rating), 0) == minRating.Value);
            }
            var products = await query
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            ViewBag.Search = search;
            ViewBag.MinRating = minRating;

            return View(products);
        }
    }
}