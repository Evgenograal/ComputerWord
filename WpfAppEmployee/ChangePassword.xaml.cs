using BCrypt;
using Data;
using Models;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace WpfAppEmployee
{
    /// <summary>
    /// Логика взаимодействия для ChangePassword.xaml
    /// </summary>
    public partial class ChangePassword : Window
    {
        private readonly User _currentUser;
        private readonly AppDbContext _context;
        public ChangePassword(User user, AppDbContext context)
        {
            InitializeComponent();
            _currentUser = user;
            _context = context;
            Owner = Application.Current.MainWindow;
        }

        // Метод-триггер изменения в полях ввода
        private void OnPasswordChanged(object sender, EventArgs e) => UpdateButtonState();

        // Активация кнопки только при всех заполенных полях
        private void UpdateButtonState() 
        {
            BtnChange.IsEnabled = !string.IsNullOrWhiteSpace(TxtConfirmPassword.Password) && !string.IsNullOrWhiteSpace(TxtNewPassword.Password) && !string.IsNullOrWhiteSpace(TxtOldPassword.Password);
        }

        private async void BtnChange_Click(object sender, RoutedEventArgs e)
        {
            string oldPass = TxtOldPassword.Password;
            string newPass = TxtNewPassword.Password;
            string confirmPass = TxtConfirmPassword.Password;

            // Совпадение
            if (newPass != confirmPass)
            {
                ShowError("❌ Новые пароли не совпадают");
                return;
            }

            // Сложность
            var passwordRegex = new Regex(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^\da-zA-Z]).{8,}$");
            if (!passwordRegex.IsMatch(newPass))
            {
                ShowError("❌ Пароль слишком слабый! Нужны: 8+ символов, заглавная, строчная, цифра и спецсимвол (@#$!).");
                return;
            }

            try
            {
                BtnChange.IsEnabled = false;

                // Проверка старого пароля
                bool isOldCorrect = await Task.Run(() => BCrypt.Net.BCrypt.Verify(oldPass, _currentUser.PasswordHash));
                if (!isOldCorrect)
                {
                    ShowError("❌ Неверный текущий пароль");
                    return;
                }

                // Проверка на повтор паролей
                bool isSameAsOld = await Task.Run(() => BCrypt.Net.BCrypt.Verify(newPass, _currentUser.PasswordHash));
                if (isSameAsOld)
                {
                    ShowError("❌ Новый пароль не должен совпадать со старым");
                    return;
                }

                // Хеширование и установка нового пароля пользователя
                string newHash = await Task.Run(() => BCrypt.Net.BCrypt.HashPassword(newPass));
                _currentUser.PasswordHash = newHash;

                await _context.SaveChangesAsync();

                MessageBox.Show("Пароль успешно изменён!", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
                this.Close();
            }
            catch (Exception ex)
            {
                // Вызов метода для отображения ошибки
                ShowError($"❌ Ошибка сохранения: {ex.Message}");
            }
            finally
            {
                BtnChange.IsEnabled = true;
            }
        }

        // Вывод ошибки на форму
        private void ShowError (string message)
        {
            LblError.Text = message;
            _ = Task.Delay(5000).ContinueWith(_ => Application.Current.Dispatcher.Invoke(() => LblError.Text = ""),
                TaskScheduler.FromCurrentSynchronizationContext());
        }
    }
}
