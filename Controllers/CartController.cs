using System.Security.Claims;
using InventoryApp.Data;
using InventoryApp.Models;
using InventoryApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryApp.Controllers
{
    [Authorize]
    public class CartController : Controller
    {
        private readonly AppDbContext _context;

        public CartController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var cart = HttpContext.Session.GetCart();
            return View(cart);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int productId, int quantity = 1)
        {
            if (quantity < 1) quantity = 1;

            var product = await _context.Products.FindAsync(productId);
            if (product == null) return NotFound();

            if (product.Quantity < quantity)
            {
                TempData["Error"] = $"Only {product.Quantity} left in stock for {product.Name}.";
                return RedirectToAction("Index", "Product");
            }

            var cart = HttpContext.Session.GetCart();
            var existing = cart.FirstOrDefault(x => x.ProductId == productId);

            var desiredQty = (existing?.Quantity ?? 0) + quantity;
            if (desiredQty > product.Quantity)
            {
                TempData["Error"] = $"Cannot add more than {product.Quantity} of {product.Name}.";
                return RedirectToAction(nameof(Index));
            }

            if (existing == null)
            {
                cart.Add(new CartItemDto
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    UnitPrice = product.Price,
                    Quantity = quantity
                });
            }
            else
            {
                existing.Quantity = desiredQty;
            }

            HttpContext.Session.SaveCart(cart);
            TempData["Message"] = $"Added {product.Name} to cart.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Remove(int productId)
        {
            var cart = HttpContext.Session.GetCart();
            cart.RemoveAll(x => x.ProductId == productId);
            HttpContext.Session.SaveCart(cart);
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateQuantity(int productId, int quantity)
        {
            var cart = HttpContext.Session.GetCart();
            var item = cart.FirstOrDefault(x => x.ProductId == productId);
            if (item == null) return RedirectToAction(nameof(Index));

            if (quantity < 1)
            {
                TempData["Error"] = "Quantity must be at least 1.";
                return RedirectToAction(nameof(Index));
            }

            var product = await _context.Products.FindAsync(productId);
            if (product == null)
            {
                cart.RemoveAll(x => x.ProductId == productId);
                HttpContext.Session.SaveCart(cart);
                TempData["Error"] = "Product is no longer available.";
                return RedirectToAction(nameof(Index));
            }

            if (quantity > product.Quantity)
            {
                TempData["Error"] = $"Only {product.Quantity} left in stock for {product.Name}.";
                return RedirectToAction(nameof(Index));
            }

            item.Quantity = quantity;
            HttpContext.Session.SaveCart(cart);
            TempData["Message"] = $"Updated quantity for {product.Name}.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PlaceOrder(string? notes)
        {
            var cart = HttpContext.Session.GetCart();
            if (cart.Count == 0)
            {
                TempData["Error"] = "Your cart is empty.";
                return RedirectToAction(nameof(Index));
            }

            var userIdRaw = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdRaw, out var userId))
            {
                return Challenge();
            }

            await using var tx = await _context.Database.BeginTransactionAsync();

            var productIds = cart.Select(c => c.ProductId).Distinct().ToList();
            var products = await _context.Products
                .Where(p => productIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id);

            var ordersToCreate = new List<Order>();
            var now = DateTime.Now;

            foreach (var item in cart)
            {
                if (!products.TryGetValue(item.ProductId, out var product))
                {
                    TempData["Error"] = $"Product '{item.ProductName}' no longer exists.";
                    return RedirectToAction(nameof(Index));
                }

                if (product.Quantity < item.Quantity)
                {
                    TempData["Error"] = $"Insufficient stock for {product.Name} (available: {product.Quantity}).";
                    return RedirectToAction("Index", "Home");
                }

                product.Quantity -= item.Quantity;

                ordersToCreate.Add(new Order
                {
                    UserId = userId,
                    ProductId = product.Id,
                    Quantity = item.Quantity,
                    TotalPrice = product.Price * item.Quantity,
                    Status = "Pending",
                    Notes = string.IsNullOrWhiteSpace(notes) ? string.Empty : notes.Trim(),
                    OrderedAt = now
                });
            }

            _context.Orders.AddRange(ordersToCreate);
            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            HttpContext.Session.ClearCart();
            TempData["Message"] = $"Order placed ({ordersToCreate.Count} item(s)).";
            return RedirectToAction(nameof(Confirmation));
        }

        public IActionResult Confirmation()
        {
            return View();
        }
    }
}
