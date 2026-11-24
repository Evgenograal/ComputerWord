using Microsoft.AspNetCore.Mvc;
using Data;
using Microsoft.EntityFrameworkCore;
using Models;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Website.Controllers
{
    public class FavoritesController : Controller
    {
        private readonly AppDbContext _context;

        public FavoritesController(AppDbContext context)
        {
            _context = context;
        }

        // ID текущего пользователя
        private int? GetCurrentUserId()
        {
            return HttpContext.Session.GetInt32("UserId");
        }

        // Страница избранного
        public async Task<IActionResult> Index()
        {
            var userId = GetCurrentUserId();
            List<int> favoriteProductIds = new List<int>();

            if (userId.HasValue)
            {
                // Список ID избранных товаров
                favoriteProductIds = await _context.UserFavorites
                    .Where(uf => uf.UserId == userId.Value)
                    .Select(uf => uf.ProductId)
                    .ToListAsync();
            }

            ViewBag.FavoriteProductIds = favoriteProductIds;

            // товары из БД
            List<Product> favorites = new List<Product>();

            if (favoriteProductIds.Any())
            {
                favorites = await _context.Products
                    .Include(p => p.Stocks)
                    .Include(p => p.Category)
                    .Where(p => favoriteProductIds.Contains(p.Id))
                    .ToListAsync();
            }

            // Наличие
            foreach (var product in favorites)
            {
                product.TotalStockQuantity = product.Stocks?.Sum(s => s.Quantity) ?? 0;
            }

            ViewBag.Favorites = favorites;
            return View(favorites);
        }

        // Добавить в избранное
        [HttpPost]
        public async Task<IActionResult> Add(int productId)
        {
            var userId = GetCurrentUserId();

            if (!userId.HasValue)
                return Json(new { success = false, message = "Необходимо авторизоваться" });

            // Проверяем существование товара
            if (!await _context.Products.AnyAsync(p => p.Id == productId))
                return Json(new { success = false, message = "Товар не найден" });

            // Проверка уже в избранном
            var exists = await _context.UserFavorites
                .AnyAsync(uf => uf.UserId == userId.Value && uf.ProductId == productId);

            if (!exists)
            {
                _context.UserFavorites.Add(new UserFavorite
                {
                    UserId = userId.Value,
                    ProductId = productId,
                    AddedAt = DateTime.Now
                });
                await _context.SaveChangesAsync();
            }

            return Json(new { success = true });
        }

        // Удалить из избранного
        [HttpPost]
        public async Task<IActionResult> Remove(int productId)
        {
            var userId = GetCurrentUserId();

            if (!userId.HasValue)
                return Json(new { success = false, message = "Необходимо авторизоваться" });

            var favorite = await _context.UserFavorites
                .FirstOrDefaultAsync(uf => uf.UserId == userId.Value && uf.ProductId == productId);

            if (favorite != null)
            {
                _context.UserFavorites.Remove(favorite);
                await _context.SaveChangesAsync();
            }

            return Json(new { success = true });
        }

        // Переключить статус (добавить/удалить)
        [HttpPost]
        public async Task<IActionResult> Toggle(int productId)
        {
            var userId = GetCurrentUserId();

            if (!userId.HasValue)
                return Json(new { success = false, message = "Необходимо авторизоваться" });

            // Существование товара
            if (!await _context.Products.AnyAsync(p => p.Id == productId))
                return Json(new { success = false, message = "Товар не найден" });

            var favorite = await _context.UserFavorites
                .FirstOrDefaultAsync(uf => uf.UserId == userId.Value && uf.ProductId == productId);

            bool isAdded;

            if (favorite != null)
            {
                _context.UserFavorites.Remove(favorite);
                isAdded = false;
            }
            else
            {
                _context.UserFavorites.Add(new UserFavorite
                {
                    UserId = userId.Value,
                    ProductId = productId,
                    AddedAt = DateTime.Now
                });
                isAdded = true;
            }

            await _context.SaveChangesAsync();

            return Json(new { success = true, isAdded = isAdded });
        }
    }
}