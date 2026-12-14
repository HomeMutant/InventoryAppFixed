using InventoryApp.Data;
using InventoryApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace InventoryApp.Controllers
{
    [Authorize(Roles = "User")]
    public class ReviewController : Controller
    {
        private readonly AppDbContext _db;

        public ReviewController(AppDbContext db)
        {
            _db = db;
        }

        private async Task<int?> GetCurrentUserId()
        {
            var email = User.FindFirstValue(ClaimTypes.Email);

            var user = await _db.Users
                .FirstOrDefaultAsync(u => u.Email == email);

            return user?.Id;
        }

        [HttpGet]
        public async Task<IActionResult> Create(int productId)
        {
            var userId = await GetCurrentUserId();

            if (userId == null)
                return Unauthorized();

            var hasCompletedOrder = await _db.Orders.AnyAsync(o =>
                o.UserId == userId &&
                o.ProductId == productId &&
                o.Status == "Completed");

            if (!hasCompletedOrder)
                return Forbid();

            var product = await _db.Products
                .FirstOrDefaultAsync(p => p.Id == productId);

            if (product == null)
                return NotFound();

            var existingReview = await _db.ProductReviews
                .FirstOrDefaultAsync(r =>
                    r.UserId == userId &&
                    r.ProductId == productId);

            ViewBag.ProductName = product.Name;
            ViewBag.ProductId = productId;

            if (existingReview != null)
                return View(existingReview);

            return View(new ProductReview
            {
                ProductId = productId,
                Rating = 5
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProductReview model)
        {
            var userId = await GetCurrentUserId();

            if (userId == null)
                return Unauthorized();

            var hasCompletedOrder = await _db.Orders.AnyAsync(o =>
                o.UserId == userId &&
                o.ProductId == model.ProductId &&
                o.Status == "Completed");

            if (!hasCompletedOrder)
                return Forbid();

            var product = await _db.Products
                .FirstOrDefaultAsync(p => p.Id == model.ProductId);

            if (product == null)
                return NotFound();

            var existingReview = await _db.ProductReviews
                .FirstOrDefaultAsync(r =>
                    r.UserId == userId &&
                    r.ProductId == model.ProductId);

            if (!ModelState.IsValid)
            {
                ViewBag.ProductName = product.Name;
                ViewBag.ProductId = model.ProductId;
                return View(model);
            }

            if (existingReview != null)
            {
                existingReview.Rating = model.Rating;
                existingReview.Comment = model.Comment?.Trim();
                existingReview.UpdatedAt = DateTime.Now;
            }
            else
            {
                var review = new ProductReview
                {
                    UserId = userId.Value,
                    ProductId = model.ProductId,
                    Rating = model.Rating,
                    Comment = model.Comment?.Trim(),
                    CreatedAt = DateTime.Now
                };

                _db.ProductReviews.Add(review);
            }

            await _db.SaveChangesAsync();

            TempData["Success"] = "Your review has been saved.";

            return RedirectToAction("Index", "Home");
        }
    }
}