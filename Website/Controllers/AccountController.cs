using Data;
using Microsoft.AspNetCore.Mvc;
using Website.Services;

namespace Website.Controllers
{
    public class AccountController : Controller
    {
        private readonly AuthService _authService;
        private readonly AppDbContext _context;

        public AccountController(AuthService authService, AppDbContext context)
        {
            _authService = authService;
            _context = context;
        }

        // Логика страницы профиля
        public async Task<IActionResult> Index()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return RedirectToAction("LoginOrRegister", "Auth");

            var user = await _authService.GetUserByEmailAsync(
                HttpContext.Session.GetString("UserEmail"));

            if (user == null)
                return RedirectToAction("LoginOrRegister", "Auth");

            ViewData["Title"] = "Личный кабинет";
            return View(user);
        }

        // Изменение пароля через модальное окно
        [HttpPost]
        public async Task<IActionResult> ChangePassword(string newPassword, string confirmPassword)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return Json(new { success = false, message = "Пользователь не авторизован" });

            if (newPassword != confirmPassword)
                return Json(new { success = false, message = "Пароли не совпадают" });

            if (newPassword.Length < 8)
                return Json(new { success = false, message = "Пароль должен содержать минимум 8 символов" });

            bool hasDigit = newPassword.Any(char.IsDigit);
            bool hasLetter = newPassword.Any(char.IsLetter);
            bool hasUpper = newPassword.Any(char.IsUpper);
            bool hasLower = newPassword.Any(char.IsLower);

            if (!hasDigit || !hasLetter || !hasUpper || !hasLower)
                return Json(new
                {
                    success = false,
                    message = "Пароль должен содержать: заглавные и строчные буквы, цифры"
                });

            var user = await _context.Users.FindAsync(userId);
            if (user == null)
                return Json(new { success = false, message = "Пользователь не найден" });

            user.PasswordHash = _authService.HashPassword(newPassword);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Пароль успешно изменен" });
        }


        // Удаление профиля
        [HttpPost]
        public async Task<IActionResult> DeleteProfile()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
                return Json(new { success = false, message = "Пользователь не авторизован" });

            var user = await _context.Users.FindAsync(userId);
            if (user == null)
                return Json(new { success = false, message = "Пользователь не найден" });

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();

            HttpContext.Session.Clear();

            return Json(new { success = true, message = "Профиль удален" });
        }
    }
}
