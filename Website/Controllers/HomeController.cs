using Data;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using Website.Models;
using Microsoft.EntityFrameworkCore;

namespace Website.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;

        public HomeController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            ViewData["Title"] = "Компьютерный мир";

            // Новости
            var news = await _context.News
                .Where(n => n.IsPublished)
                .OrderByDescending(n => n.PublishedAt)
                .Take(5)
                .ToListAsync();

            // Товар дня
            var productsOfDay = await _context.Products
                .Include(p => p.Stocks)
                .Where(p => p.IsProductOfTheDay && p.IsVisible)
                .ToListAsync();

            // Популярные товары
            var popularProducts = await _context.Products
                .Include(p => p.Stocks)
                .Where(p => p.IsVisible)
                .OrderByDescending(p => p.Price)
                .Take(12)
                .ToListAsync();

            // Наличие
            foreach (var product in productsOfDay)
            {
                product.TotalStockQuantity = product.Stocks?.Sum(s => s.Quantity) ?? 0;
            }

            foreach (var product in popularProducts)
            {
                product.TotalStockQuantity = product.Stocks?.Sum(s => s.Quantity) ?? 0;
            }

            ViewBag.News = news;
            ViewBag.ProductsOfDay = productsOfDay;
            ViewBag.PopularProducts = popularProducts;

            // Избранные товары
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

            return View();
        }


        public IActionResult HowToChoose() => View();
        public IActionResult ServiceCenter() => View();
        public IActionResult CorporateClients() => View();
        public IActionResult PartnerProgram() => View();
        public IActionResult FAQ() => View();
        public IActionResult DeliveryAndPayment() => View();
        public IActionResult WarrantyAndReturn() => View();
        public IActionResult OrderStorage() => View();
        public IActionResult TrackOrder() => View();
        public IActionResult Reviews() => View();
        public IActionResult Privacy() => View();
        public IActionResult UserAgreement() => View();
        public IActionResult Offer() => View();
    }
}
