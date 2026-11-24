using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Data;
using Models;

namespace Website.Controllers
{
    public class SystemController : Controller
    {
        private readonly AppDbContext _context;

        public SystemController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Maintenance( )
        {
            // Получение текущего статуса
            var systemStatus = await _context.SystemStatuses
                .Include(s => s.UpdatedByUser)
                .Where(s => s.IsActive)
                .OrderByDescending(s => s.UpdatedAt)
                .FirstOrDefaultAsync();

            // Сценарий штатного режима
            if (systemStatus == null || systemStatus.Mode == SystemMode.Normal)
            {
                return RedirectToAction("Index", "Home");
            }

            // Сообщение клиенту
            ViewBag.ClientMessage = systemStatus.ClientMessage ?? "Система временно недоступна. Приносим извинения за неудобства.";
            ViewBag.Mode = systemStatus.Mode;

            return View();
        }

        [HttpGet("/api/system-status")]
        public async Task<IActionResult> GetSystemStatus() 
        {
            var systemStatus = await _context.SystemStatuses
                .Where(s => s.IsActive)
                .OrderByDescending(s => s.UpdatedAt)
                .FirstOrDefaultAsync();

            return Ok(new
            {
                mode = systemStatus?.Mode.ToString() ?? "Normal",
                clientMessage = systemStatus?.ClientMessage,
                IsActive = systemStatus?.IsActive ?? true
            });
        }
    }
}
