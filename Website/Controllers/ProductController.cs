using Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Models;
using System.Text.Json;

namespace Website.Controllers
{
    public class ProductController : Controller
    {
        private readonly AppDbContext _context;

        public ProductController(AppDbContext context) => _context = context;

        public async Task<IActionResult> Details(int id)
        {
            var product = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Stocks).ThenInclude(s => s.Branch)
                .Include(p => p.Reviews)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null) return NotFound();

            // Общее количество
            product.TotalStockQuantity = product.Stocks?.Sum(s => s.Quantity) ?? 0;

            // Считаем рейтинг по одобренным отзывам
            var reviews = product.Reviews?.Where(r => r.IsApproved).ToList() ?? new List<Review>();

            ViewBag.Reviews = reviews;

            ViewBag.AverageRating = reviews.Any()
                ? Math.Round(reviews.Average(r => r.Rating), 1)
                : 0.0;

            ViewBag.AuthorName = User.Identity.IsAuthenticated
                ? User.Identity.Name
                : "";

            var userId = HttpContext.Session.GetInt32("UserId");
            bool isFavorite = false;

            if (userId.HasValue)
            {
                isFavorite = await _context.UserFavorites
                    .AnyAsync(uf => uf.UserId == userId.Value && uf.ProductId == id);
            }

            ViewBag.IsFavorite = isFavorite;

            return View(product);
        }

        // Добавление отзыва
        [HttpPost]
        public async Task<IActionResult> AddReview(int productId, string authorName, int rating, string content)
        {
            if (string.IsNullOrWhiteSpace(authorName) || string.IsNullOrWhiteSpace(content))
            {
                TempData["Error"] = "Заполните все поля";
                return RedirectToAction("Details", new { id = productId });
            }

            var review = new Review
            {
                ProductId = productId,
                AuthorName = authorName,
                Rating = rating,
                Content = content,
                CreatedAt = DateTime.Now,
                IsApproved = true
            };

            _context.Reviews.Add(review);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Отзыв опубликован!";
            return RedirectToAction("Details", new { id = productId });
        }
    }
}
