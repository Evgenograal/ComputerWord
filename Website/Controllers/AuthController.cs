using Microsoft.AspNetCore.Mvc;
using Website.Services;
using Models;

namespace Website.Controllers
{
    public class AuthController : Controller
    {
        private readonly AuthService _authService;

        public AuthController(AuthService authService)
        {
            _authService = authService;
        }

        // Главная страница входа
        public IActionResult LoginOrRegister() => View();

        [HttpPost]
        public async Task<IActionResult> LoginOrRegister(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                ViewBag.Error = "Введите email";
                return View();
            }

            await _authService.CreateAndSendCodeAsync(email);
            HttpContext.Session.SetString("TempEmail", email);

            var user = await _authService.GetUserByEmailAsync(email);

            if (user != null && !string.IsNullOrEmpty(user.PasswordHash))
            {
                return RedirectToAction("LoginByPassword");
            }

            return RedirectToAction("CheckCode");
        }

        public IActionResult LoginByPassword() => View();

        // Логика страницы входа по паролю
        [HttpPost]
        public async Task<IActionResult> LoginByPassword(string email, string password)
        {
            var user = await _authService.GetUserByEmailAsync(email);

            if (user == null)
            {
                ViewBag.Error = "Пользователь не найден";
                return View();
            }

            if (!_authService.VerifyPassword(password, user.PasswordHash))
            {
                ViewBag.Error = "Неверный пароль";
                return View();
            }

            HttpContext.Session.SetInt32("UserId", user.Id);
            HttpContext.Session.SetString("UserEmail", user.Email);
            HttpContext.Session.SetString("Username", user.Username);
            HttpContext.Session.SetInt32("RoleId", user.RoleId);

            return RedirectToAction("Index", "Home");
        }

        public async Task<IActionResult> CheckCode()
        {
            var email = HttpContext.Session.GetString("TempEmail");
            if (string.IsNullOrEmpty(email))
                return RedirectToAction("LoginOrRegister");

            ViewBag.Email = email;
            return View();
        }

        
        // Вход по коду
        [HttpPost]
        public async Task<IActionResult> CheckCode(string code)
        {
            var email = HttpContext.Session.GetString("TempEmail");

            if (await _authService.VerifyCodeAsync(email, code))
            {
                var user = await _authService.GetUserByEmailAsync(email);

                if (user == null)
                {
                    return RedirectToAction("SetPassword");
                }
                else
                {
                    HttpContext.Session.SetInt32("UserId", user.Id);
                    HttpContext.Session.SetString("UserEmail", user.Email);
                    HttpContext.Session.SetString("Username", user.Username);
                    HttpContext.Session.SetInt32("RoleId", user.RoleId);

                    return RedirectToAction("Index", "Home");
                }
            }
            else
            {
                ViewBag.Error = "Неверный или истекший код";
                ViewBag.Email = email;
                return View();
            }
        }

        public async Task<IActionResult> SetPassword()
        {
            var email = HttpContext.Session.GetString("TempEmail");
            if (string.IsNullOrEmpty(email))
                return RedirectToAction("LoginOrRegister");

            ViewBag.Email = email;
            return View();
        }

        // Вход по паролю
        [HttpPost]
        public async Task<IActionResult> SetPassword(string username, string password, string confirmPassword, string firstName, string lastName)
        {
            var email = HttpContext.Session.GetString("TempEmail");

            if (string.IsNullOrWhiteSpace(firstName)) { ViewBag.Error = "Введите имя"; ViewBag.Email = email; return View(); }
            if (string.IsNullOrWhiteSpace(lastName)) { ViewBag.Error = "Введите фамилию"; ViewBag.Email = email; return View(); }
            if (string.IsNullOrWhiteSpace(username)) { ViewBag.Error = "Введите никнейм"; ViewBag.Email = email; return View(); }
            if (password != confirmPassword) { ViewBag.Error = "Пароли не совпадают"; ViewBag.Email = email; return View(); }

            if (password.Length < 8)
            {
                ViewBag.Error = "Пароль должен содержать минимум 8 символов";
                ViewBag.Email = email;
                return View();
            }

            bool hasDigit = password.Any(char.IsDigit);
            bool hasLetter = password.Any(char.IsLetter);
            bool hasUpper = password.Any(char.IsUpper);
            bool hasLower = password.Any(char.IsLower);

            if (!hasDigit || !hasLetter || !hasUpper || !hasLower)
            {
                ViewBag.Error = "Пароль должен содержать заглавные и строчные буквы, а также цифры";
                ViewBag.Email = email;
                return View();
            }

            var user = await _authService.CreateUserAsync(email, username, password, firstName, lastName);

            HttpContext.Session.SetInt32("UserId", user.Id);
            HttpContext.Session.SetString("UserEmail", user.Email);
            HttpContext.Session.SetString("Username", user.Username);
            HttpContext.Session.SetInt32("RoleId", user.RoleId);
            HttpContext.Session.Remove("TempEmail");

            return RedirectToAction("Index", "Home");
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("LoginOrRegister", "Auth");
        }
    }
}