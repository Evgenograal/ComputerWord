using Data;
using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Models;
using BCrypt.Net;

namespace WpfAppEmployee
{
    /// <summary>
    /// Логика взаимодействия для LoginWindow.xaml
    /// </summary>
    public partial class LoginWindow : Window
    {
        private readonly AppDbContext _context;
        public LoginWindow(AppDbContext context)
        {
            InitializeComponent();
            _context = context;
        }

        // Метожы сброса изменения в полях
        private void TxtLogin_TextChanged(object sender, TextChangedEventArgs e) => UpdateButtonState();
        private void TxtPassword_PasswordChanged(object sender, RoutedEventArgs e) => UpdateButtonState();

        // Включение кнопки войти в том случае если логин и пароль введены
        private void UpdateButtonState() 
        {
            BtnLogin.IsEnabled = !string.IsNullOrWhiteSpace(TxtLogin.Text) && !string.IsNullOrWhiteSpace(TxtPassword.Password);
        }

        // Логика входа, вызываемая кнопкой войти
        private async void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            string login = TxtLogin.Text.Trim();
            string password = TxtPassword.Password;

            try
            {
                // Запрос на получение данных ищ БД
                var user = await _context.Users
                    .Include(u => u.Role)
                    .FirstOrDefaultAsync(u => u.Username == login);

                if (user == null) // Пользователя нету в БД
                {
                    ShowError("❌ Пользователь не найден");
                    await AuditLogger.LogAsync(_context, null, "ОШИБКА_ВХОДА", "Auth", $"Пользователь не найден: {login}", false);
                    return;
                }

                // Проверка статуса системы
                var systemStatus = await _context.SystemStatuses.FirstOrDefaultAsync();
                if (systemStatus != null && systemStatus.IsActive)
                {
                    if (systemStatus.Mode == SystemMode.Maintenance)
                    {
                        if (user.Role.Name != "Admin")
                        {
                            // Отображение ошибки входа в случае пользователя без роли админа 
                            ShowError($"🔧 Техобслуживание\n\n{systemStatus.EmployeeMessage}");

                            // Запись в журнал аудита
                            await AuditLogger.LogAsync(_context, user.Id, "ОТКАЗ_ВХОДА_ТЕХРАБОТЫ", "System",
                                $"Доступ запрещён: {user.Role.Name} пытался войти во время техобслуживания", false);
                            return;
                        }
                    }
                    
                    // Лишняя логика, которую можно дорабоать через токен сессии
                    else if (systemStatus.Mode == SystemMode.Inventory)
                    {
                        if (user.Role.Name == "Client")
                        {
                            ShowError($"📦 Инвентаризация\n\n{systemStatus.ClientMessage}");
                            await AuditLogger.LogAsync(_context, user.Id, "ОТКАЗ_ВХОДА_ИНВЕНТАРИЗАЦИЯ", "Auth", "Клиент заблокирован", false);
                            return;
                        }
                    }
                }

                // Проверка верности пароля
                if (!BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
                {
                    ShowError("❌ Неверный пароль");
                    await AuditLogger.LogAsync(_context, null, "ОШИБКА_ВХОДА", "Auth", $"Неверный пароль: {login}", false);
                    return;
                }

                // Случайный клиент получил доступ к приложению
                if (user.Role.Name == "Client")
                {
                    ShowError("❌ Клиенты входят через сайт");
                    return;
                }

                // Успешный вход
                await AuditLogger.LogAsync(_context, user.Id, "ВХОД_В_СИСТЕМУ", "Auth", "Успешная авторизация", true); // Запись в аудит об успешном входе
                App.CurrentUserId = user.Id;
                var mainWindow = new MainWindow(user);
                mainWindow.Show();
                this.Close();
            }
            catch (Exception ex)
            {
                // Вызов метода отображения ошибки
                ShowError($"❌ Ошибка: {ex.Message}");
            }
        }

        // Метод вывода ошибки на окно с задержкой в 5 секунд
        private void ShowError(string error)
        {
            LblError.Text = error;
            _ = Task.Delay(5000).ContinueWith(_ =>
            Application.Current.Dispatcher.Invoke(() => LblError.Text = ""),
            TaskScheduler.FromCurrentSynchronizationContext());
        }
    }
}
