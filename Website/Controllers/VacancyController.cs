using Microsoft.AspNetCore.Mvc;
using Data;
using Models;
using Microsoft.EntityFrameworkCore;

namespace Website.Controllers
{
    public class VacancyController : Controller
    {
        private readonly AppDbContext _context;

        public VacancyController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            ViewData["Title"] = "Вакансии";

            var vacancies = await _context.Vacancies
                .Where(v => v.IsActive)
                .OrderByDescending(v => v.CreatedAt)
                .ToListAsync();

            return View(vacancies);
        }
    }
}
