using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Data;
using Models;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using Website.ViewModels;

namespace Website.Controllers
{
    public class CartController : Controller
    {
        private readonly AppDbContext _context;

        public CartController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var userId = GetCurrentUserId();

            if (!userId.HasValue)
            {
                return RedirectToAction("LoginOrRegister", "Auth");
            }

            var cartItems = await _context.CartItems
                .Where(ci => ci.UserId == userId.Value)
                .Include(ci => ci.Product)
                    .ThenInclude(p => p.Stocks)
                .Include(ci => ci.Product)
                    .ThenInclude(p => p.Category)
                .ToListAsync();

            var viewModel = new CartViewModel();

            foreach (var item in cartItems)
            {
                // Общее наличие товара
                int totalStock = item.Product.Stocks?.Sum(s => s.Quantity) ?? 0;

                viewModel.Items.Add(new CartItemViewModel
                {
                    CartItemId = item.Id,
                    ProductId = item.Product.Id,
                    ProductName = item.Product.Name,
                    ProductImageUrl = item.Product.ImageUrl,
                    ProductPrice = item.Product.Price,
                    Quantity = item.Quantity,
                    AvailableStock = totalStock
                });
            }

            return View(viewModel);
        }

        // Добавить
        [HttpPost]
        public async Task<IActionResult> Add(int productId, int quantity = 1)
        {
            var userId = GetCurrentUserId();

            if (!userId.HasValue)
            {
                return Json(new { success = false, message = "Необходимо авторизоваться" });
            }

            // Проверяем товар
            var product = await _context.Products.FindAsync(productId);
            if (product == null)
            {
                return Json(new { success = false, message = "Товар не найден" });
            }

            // Наличие
            int totalStock = await _context.ProductStocks
                .Where(s => s.ProductId == productId)
                .SumAsync(s => s.Quantity);

            if (totalStock < quantity)
            {
                return Json(new { success = false, message = "Недостаточно товара на складе" });
            }

            // Существующий товар в корзине
            var cartItem = await _context.CartItems
                .FirstOrDefaultAsync(ci => ci.UserId == userId.Value && ci.ProductId == productId);

            if (cartItem == null)
            {
                // Добавляем
                cartItem = new CartItem
                {
                    UserId = userId.Value,
                    ProductId = productId,
                    Quantity = quantity
                };
                _context.CartItems.Add(cartItem);
            }
            else
            {
                // Обновляем количество
                int newQuantity = cartItem.Quantity + quantity;
                if (newQuantity <= totalStock)
                {
                    cartItem.Quantity = newQuantity;
                }
                else
                {
                    return Json(new { success = false, message = "Превышено доступное количество" });
                }
            }

            await _context.SaveChangesAsync();
            return Json(new { success = true, message = "Товар добавлен в корзину" });
        }

        // Удалить
        [HttpPost]
        public async Task<IActionResult> Remove(int cartItemId)
        {
            var userId = GetCurrentUserId();

            if (!userId.HasValue)
            {
                return Json(new { success = false, message = "Необходимо авторизоваться" });
            }

            var item = await _context.CartItems
                .FirstOrDefaultAsync(ci => ci.Id == cartItemId && ci.UserId == userId.Value);

            if (item != null)
            {
                _context.CartItems.Remove(item);
                await _context.SaveChangesAsync();
            }

            return Json(new { success = true });
        }

        // Обновить количество
        [HttpPost]
        public async Task<IActionResult> UpdateQuantity(int cartItemId, int quantity)
        {
            var userId = GetCurrentUserId();

            if (!userId.HasValue)
            {
                return Json(new { success = false, message = "Необходимо авторизоваться" });
            }

            if (quantity < 1)
            {
                return await Remove(cartItemId);
            }

            var item = await _context.CartItems
                .Include(ci => ci.Product)
                    .ThenInclude(p => p.Stocks)
                .FirstOrDefaultAsync(ci => ci.Id == cartItemId && ci.UserId == userId.Value);

            if (item == null)
            {
                return Json(new { success = false, message = "Товар не найден в корзине" });
            }

            // Наличие
            int totalStock = item.Product.Stocks?.Sum(s => s.Quantity) ?? 0;

            if (quantity > totalStock)
            {
                return Json(new { success = false, message = "Недостаточно товара на складе" });
            }

            item.Quantity = quantity;
            await _context.SaveChangesAsync();

            return Json(new { success = true });
        }

        // Очистить корзину
        [HttpPost]
        public async Task<IActionResult> Clear()
        {
            var userId = GetCurrentUserId();

            if (!userId.HasValue)
            {
                return Json(new { success = false, message = "Необходимо авторизоваться" });
            }

            var items = await _context.CartItems
                .Where(ci => ci.UserId == userId.Value)
                .ToListAsync();

            if (items.Any())
            {
                _context.CartItems.RemoveRange(items);
                await _context.SaveChangesAsync();
            }

            return Json(new { success = true });
        }

        // Вспомогательный метод
        private int? GetCurrentUserId()
        {
            return HttpContext.Session.GetInt32("UserId");
        }
    }
}