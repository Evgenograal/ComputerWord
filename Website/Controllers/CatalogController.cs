using Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Website.Controllers
{
    public class CatalogController : Controller
    {
        private readonly AppDbContext _context;

        public CatalogController(AppDbContext context) => _context = context;

        public async Task<IActionResult> Index(int? categoryId, decimal? minPrice, decimal? maxPrice, bool? inStock, string sortBy, int count = 9)
        {
            // Базовый запрос
            var query = _context.Products
                .Include(p => p.Stocks)
                .ThenInclude(p => p.Branch)
                .AsQueryable();

            if (categoryId.HasValue)
            {
                var categoryIds = new List<int> { categoryId.Value };

                // Получаем подкатегории
                var subCategories = await _context.Categories
                    .Where(c => c.ParentId == categoryId.Value)
                    .ToListAsync();

                foreach (var sub in subCategories)
                {
                    categoryIds.Add(sub.Id);

                    // вложенность 3-го уровня
                    var subSubCategories = await _context.Categories
                        .Where(c => c.ParentId == sub.Id)
                        .Select(c => c.Id)
                        .ToListAsync();

                    categoryIds.AddRange(subSubCategories);
                }
                query = query.Where(p => categoryIds.Contains(p.CategoryId));
            }

            if (inStock == true)
            {
                query = query.Where(p => p.Stocks.Any(s => s.Quantity > 0));
            }

            if (minPrice.HasValue)   
                query = query.Where(p => p.Price >= minPrice);

            if (maxPrice.HasValue)
                query = query.Where(p => p.Price <= maxPrice);

            // Сортировка
            switch (sortBy)
            {
                case "price_asc":
                    query = query.OrderBy(p => p.Price);
                    break;
                case "price_desc":
                    query = query.OrderByDescending(p => p.Price);
                    break;
                case "popular":
                    query = query.OrderByDescending(p => p.Id);
                    break;
                default:
                    query = query.OrderByDescending(p => p.Id);
                    break;
            }

            var products = await query.Take(count).ToListAsync();

            foreach (var product in products)
            {
                product.TotalStockQuantity = product.Stocks?.Sum(s => s.Quantity) ?? 0;
            }

            var categories = await _context.Categories.ToListAsync();

            var userId = HttpContext.Session.GetInt32("UserId");
            var favoriteProductIds = new List<int>();

            if (userId.HasValue)
            {
                favoriteProductIds = await _context.UserFavorites
                    .Where(uf => uf.UserId == userId.Value)
                    .Select(uf => uf.ProductId)
                    .ToListAsync();
            }

            ViewBag.FavoriteProductIds = favoriteProductIds;
            ViewBag.Categories = categories;
            ViewBag.CurrentFilters = new { categoryId, minPrice, maxPrice, inStock, sortBy };
            ViewBag.CurrentCount = count;

            return View(products);
        }
    }
}