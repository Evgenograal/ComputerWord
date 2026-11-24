using Microsoft.AspNetCore.Mvc;
using Data;
using Microsoft.EntityFrameworkCore;
using Models;
using System.Linq;
using System.Threading.Tasks;
using Website.ViewModels;
using System;
using System.Collections.Generic;

namespace Website.Controllers
{
    public class OrderController : Controller
    {
        private readonly AppDbContext _context;

        public OrderController(AppDbContext context)
        {
            _context = context;
        }

        private int? GetCurrentUserId() => HttpContext.Session.GetInt32("UserId");

        // GET: Order/Checkout
        public async Task<IActionResult> Checkout(int? quickBuy)
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
                return RedirectToAction("LoginOrRegister", "Auth");

            List<CartItem> cartItems = new List<CartItem>();

            if (quickBuy.HasValue)
            {
                // Только один товар
                var product = await _context.Products
                    .Include(p => p.Stocks)
                    .FirstOrDefaultAsync(p => p.Id == quickBuy.Value);

                if (product == null)
                    return RedirectToAction("Index", "Catalog");

                // Проверка наличия
                int totalStock = product.Stocks?.Sum(s => s.Quantity) ?? 0;
                if (totalStock <= 0)
                {
                    TempData["Error"] = "Товара нет в наличии. Выберите другой товар или дождитесь поступления.";
                    return RedirectToAction("Details", "Product", new { id = quickBuy.Value });
                }

                cartItems = new List<CartItem>
        {
            new CartItem
            {
                Product = product,
                ProductId = product.Id,
                Quantity = 1,
                UserId = userId.Value
            }
        };
            }
            else
            {
                // вся корзина - обычный заказ
                cartItems = await _context.CartItems
                    .Where(c => c.UserId == userId.Value)
                    .Include(c => c.Product)
                        .ThenInclude(p => p.Stocks)
                    .ToListAsync();

                if (!cartItems.Any())
                    return RedirectToAction("Index", "Cart");

                // Наличие
                var unavailableItems = new List<string>();
                foreach (var item in cartItems)
                {
                    int stock = item.Product.Stocks?.Sum(s => s.Quantity) ?? 0;
                    if (stock <= 0)
                    {
                        unavailableItems.Add(item.Product.Name);
                    }
                }

                if (unavailableItems.Any())
                {
                    TempData["Error"] = $"Следующие товары отсутствуют: {string.Join(", ", unavailableItems)}. Удалите их из корзины или выберите другие.";
                    return RedirectToAction("Index", "Cart");
                }
            }

            var branches = await _context.Branches.ToListAsync();
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId.Value);
            string userEmail = user?.Email ?? "";

            // текущая дата + 7 дней
            DateTime storageEndTime = DateTime.Now.AddDays(7);

            var viewModel = new CheckoutViewModel
            {
                Items = cartItems.Select(c => new CheckoutItemViewModel
                {
                    ProductId = c.Product.Id,
                    ProductName = c.Product.Name,
                    UnitPrice = c.Product.Price,
                    Quantity = c.Quantity,
                    ImageUrl = c.Product.ImageUrl
                }).ToList(),
                AvailableBranches = branches.Select(b => new BranchViewModel
                {
                    Id = b.Id,
                    Name = b.Name,
                    Address = b.Adress ?? "Адрес не указан",
                    WorkTime = b.WorkTime ?? "Время работы не указано"
                }).ToList(),

                Email = userEmail,
                IsQuickOrder = quickBuy.HasValue,
                StorageEndTime = storageEndTime
            };

            return View(viewModel);
        }

        // POST: Order/Checkout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(CheckoutViewModel model)
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                TempData["Error"] = "Необходимо авторизоваться";
                return RedirectToAction("LoginOrRegister", "Auth");
            }

            if (!ModelState.IsValid)
            {
                // Ошибки валидации для диагностики
                foreach (var error in ModelState.Values.SelectMany(v => v.Errors))
                {
                    System.Diagnostics.Debug.WriteLine($"  ERROR: {error.ErrorMessage}");
                    TempData["Error"] = error.ErrorMessage;
                }

                var branches = await _context.Branches.ToListAsync();
                return View(model);
            }

            // Проверка выбора филиала
            if (!model.BranchId.HasValue)
            {
                TempData["Error"] = "Выберите филиал для получения заказа";
                var branches = await _context.Branches.ToListAsync();
                return View(model);
            }

            List<CheckoutItemViewModel> itemsToOrder = new List<CheckoutItemViewModel>();

            if (model.IsQuickOrder)
            {
                // Быстрый заказ из страницы товара
                System.Diagnostics.Debug.WriteLine($"  [QUICK BUY] Processing...");

                if (model.Items != null && model.Items.Any())
                {
                    foreach (var item in model.Items)
                    {
                        var product = await _context.Products.FindAsync(item.ProductId);
                        if (product != null)
                        {
                            itemsToOrder.Add(new CheckoutItemViewModel
                            {
                                ProductId = product.Id,
                                ProductName = product.Name,
                                UnitPrice = product.Price,
                                Quantity = item.Quantity > 0 ? item.Quantity : 1,
                                ImageUrl = product.ImageUrl
                            });
                            System.Diagnostics.Debug.WriteLine($"    Added: {product.Name} x{item.Quantity}");
                        }
                        else
                        {
                            System.Diagnostics.Debug.WriteLine($"    Product {item.ProductId} NOT FOUND");
                        }
                    }
                }

                if (!itemsToOrder.Any())
                {
                    TempData["Error"] = "Товар не найден или недоступен";
                    return RedirectToAction("Index", "Catalog");
                }
            }
            else
            {
                // Обычный заказ
                System.Diagnostics.Debug.WriteLine($"  [CART ORDER] Processing...");

                var cartItems = await _context.CartItems
                    .Where(c => c.UserId == userId.Value)
                    .Include(c => c.Product)
                    .ToListAsync();

                System.Diagnostics.Debug.WriteLine($"  Cart items count: {cartItems.Count}");

                itemsToOrder = cartItems.Select(c => new CheckoutItemViewModel
                {
                    ProductId = c.Product.Id,
                    ProductName = c.Product.Name,
                    UnitPrice = c.Product.Price,
                    Quantity = c.Quantity,
                    ImageUrl = c.Product.ImageUrl
                }).ToList();

                if (!itemsToOrder.Any())
                {
                    TempData["Error"] = "Корзина пуста";
                    return RedirectToAction("Index", "Cart");
                }
            }

            try
            {
                // Создание заказа
                var order = new Order
                {
                    Code = GenerateOrderCode(),
                    UserId = userId.Value,
                    BranchId = model.BranchId.Value,
                    TotalAmount = itemsToOrder.Sum(i => i.UnitPrice * i.Quantity),
                    Status = "Processing",
                    CreatedAt = DateTime.Now,
                    StorageTime = DateTime.Now.AddDays(7)
                };

                _context.Orders.Add(order);
                await _context.SaveChangesAsync();
                System.Diagnostics.Debug.WriteLine($"  Order created: {order.Id}");

                // Позиции заказа
                foreach (var item in itemsToOrder)
                {
                    var orderItem = new OrderItem
                    {
                        OrderId = order.Id,
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice
                    };
                    _context.OrderItems.Add(orderItem);

                    var stock = await _context.ProductStocks
                        .FirstOrDefaultAsync(ps => ps.ProductId == item.ProductId && ps.BranchId == model.BranchId.Value);

                    if (stock != null)
                    {
                        stock.Quantity -= item.Quantity;
                        if (stock.Quantity < 0) stock.Quantity = 0;
                    }
                }

                // Очистка корзины (только для обычного заказа)
                if (!model.IsQuickOrder)
                {
                    var cartItems = await _context.CartItems
                        .Where(ci => ci.UserId == userId.Value)
                        .ToListAsync();
                    _context.CartItems.RemoveRange(cartItems);
                }

                await _context.SaveChangesAsync();
                return RedirectToAction("Details", new { id = order.Id });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"  ERROR: {ex.Message}");
                TempData["Error"] = "Ошибка при создании заказа: " + ex.Message;
                return RedirectToAction("Index", "Cart");
            }
        }

        private string GenerateOrderCode()
        {
            return "ORD-" + DateTime.Now.ToString("yyyyMMdd") + "-" +
                   new Random().Next(1000, 9999).ToString();
        }


        // Данные заказа
        public async Task<IActionResult> Details(int id)
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
                return RedirectToAction("LoginOrRegister", "Auth");

            var order = await _context.Orders
                .Include(o => o.Branch)
                .Include(o => o.Items)
                    .ThenInclude(i => i.Product)
                .FirstOrDefaultAsync(o => o.Id == id && o.UserId == userId.Value);

            if (order == null)
                return NotFound();

            ViewBag.AllBranches = await _context.Branches.ToListAsync();

            var viewModel = new OrderDetailsViewModel
            {
                Id = order.Id,
                Code = order.Code,
                CreatedAt = order.CreatedAt,
                Status = order.Status,
                TotalAmount = order.TotalAmount,
                StorageTime = order.StorageTime,
                BranchId = order.BranchId,
                BranchName = order.Branch?.Name ?? "",
                BranchAddress = order.Branch?.Adress ?? "",
                Items = order.Items?.Select(i => new OrderItemViewModel
                {
                    ProductId = i.ProductId,
                    ProductName = i.Product?.Name ?? "Товар удалён",
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    ImageUrl = i.Product?.ImageUrl ?? ""
                }).ToList() ?? new List<OrderItemViewModel>()
            };

            return View(viewModel);
        }

        // Отмена заказа
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int orderId)
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
                return Json(new { success = false, message = "Необходимо авторизоваться" });

            // Товары заказа
            var order = await _context.Orders
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId.Value);

            if (order == null)
                return Json(new { success = false, message = "Заказ не найден" });

            if (order.Status == "Completed" || order.Status == "Cancelled")
                return Json(new { success = false, message = "Невозможно отменить заказ" });

            // Возвращение в наличие
            foreach (var item in order.Items)
            {
                var stock = await _context.ProductStocks
                    .FirstOrDefaultAsync(ps => ps.ProductId == item.ProductId && ps.BranchId == order.BranchId);

                if (stock != null)
                {
                    stock.Quantity += item.Quantity;
                }
                else
                {
                    _context.ProductStocks.Add(new ProductStock
                    {
                        ProductId = item.ProductId,
                        BranchId = order.BranchId,
                        Quantity = item.Quantity
                    });
                }
            }

            order.Status = "Cancelled";
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Заказ отменен. Товары возвращены на склад." });
        }


        // Смена филиала
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeBranch(int orderId, int branchId)
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
                return RedirectToAction("LoginOrRegister", "Auth");

            var order = await _context.Orders
                .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId.Value);

            if (order == null)
                return NotFound();

            if (order.Status != "Processing")
            {
                TempData["Error"] = "Нельзя изменить филиал для этого статуса заказа";
                return RedirectToAction("Details", new { id = orderId });
            }

            var branch = await _context.Branches.FindAsync(branchId);
            if (branch == null)
            {
                TempData["Error"] = "Филиал не найден";
                return RedirectToAction("Details", new { id = orderId });
            }

            order.BranchId = branchId;
            await _context.SaveChangesAsync();
            return RedirectToAction("Details", new { id = orderId });
        }

        // Получение истории заказов
        public async Task<IActionResult> History()
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue) 
                return RedirectToAction("LoginOrRegistr", "Auth");

            var orders = await _context.Orders
                .Include(o => o.Branch)
                .Include(o => o.Items)
                .Where(o => o.UserId == userId.Value)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();
            var viewModel = new OrderHistoryViewModel
            {
                ActiveOrders = orders
                    .Where(o => o.Status != "Completed" && o.Status != "Cancelled")
                    .Select(o => new OrderSummaryViewModel
                    {
                        Id = o.Id,
                        Code = o.Code,
                        CreatedAt = o.CreatedAt,
                        Status = o.Status,
                        TotalAmount = o.TotalAmount,
                        ItemsCount = o.Items.Count,
                        BranchName = o.Branch?.Name ?? ""
                    }).ToList(),

                CompletedOrders = orders
                    .Where(o => o.Status == "Completed" || o.Status == "Cancelled")
                    .Select(o => new OrderSummaryViewModel
                    {
                        Id = o.Id,
                        Code = o.Code,
                        CreatedAt = o.CreatedAt,
                        Status = o.Status,
                        TotalAmount = o.TotalAmount,
                        ItemsCount = o.Items.Count,
                        BranchName = o.Branch?.Name ?? ""
                    }).ToList(),
            };
            return View(viewModel);
        }
    }
}