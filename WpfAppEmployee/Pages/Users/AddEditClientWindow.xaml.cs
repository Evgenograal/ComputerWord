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
using System.Windows.Navigation;
using System.Windows.Shapes;
using Models;
using Microsoft.EntityFrameworkCore;
using Data;

namespace WpfAppEmployee.Pages.Users
{
    /// <summary>
    /// Логика взаимодействия для AddEditClientWindow.xaml
    /// </summary>
    public partial class AddEditClientWindow : Page
    {
        private readonly User _user;
        private readonly AppDbContext _context;
        private readonly bool _isEdit;
        private readonly Action _onSaved;
        private readonly int _clientRoleId = 4;

        public AddEditClientWindow(User user, AppDbContext context, Action onSaved = null)
        {
            InitializeComponent();
            _user = user;
            _context = context;
            _onSaved = onSaved;
            _isEdit = user != null;

            if (_isEdit)
            {
                TxtTitle.Text = "Редактировать клиента";
                TxtPasswordHint.Visibility = Visibility.Visible;
                LoadUserData();
            }

            LoadComboBoxes();
        }

        //Настройка полей ввода
        private async void LoadComboBoxes()
        {
            var clientRole = await _context.Roles.FirstOrDefaultAsync(r => r.Id == _clientRoleId);
            CmbRole.ItemsSource = new[] { clientRole }; // Отображает только одну роль клиента
            CmbRole.SelectedValue = _clientRoleId;

            var branches = await _context.Branches.ToListAsync();
            CmbBranch.ItemsSource = branches;
        }

        // Загрузка данных пользователя для редактирования
        private void LoadUserData()
        {
            TxtLastName.Text = _user.LastName;
            TxtFirstName.Text = _user.FirstName;
            TxtUsername.Text = _user.Username;
            TxtEmail.Text = _user.Email;
            CmbBranch.SelectedValue = _user.BranchId;
        }

        // Отемна и возврат назад
        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.NavigationService?.GoBack();
        }

        // Сохранение клиента
        private async void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            // Проверка заполнения всех полей
            if (string.IsNullOrWhiteSpace(TxtLastName.Text) ||
                string.IsNullOrWhiteSpace(TxtFirstName.Text) ||
                string.IsNullOrWhiteSpace(TxtUsername.Text) ||
                string.IsNullOrWhiteSpace(TxtEmail.Text))
            {
                MessageBox.Show("Заполните все обязательные поля", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                if (!_isEdit)
                {
                    // Проверка наличия пароля
                    if (string.IsNullOrWhiteSpace(TxtPassword.Password))
                    {
                        MessageBox.Show("Введите пароль", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    // Проверка уникальности логина
                    if (await _context.Users.AnyAsync(u => u.Username == TxtUsername.Text))
                    {
                        MessageBox.Show("Логин уже занят", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    // Само создание по заполненным полям ввода
                    var newClient = new User
                    {
                        LastName = TxtLastName.Text.Trim(),
                        FirstName = TxtFirstName.Text.Trim(),
                        Username = TxtUsername.Text.Trim(),
                        PasswordHash = BCrypt.Net.BCrypt.HashPassword(TxtPassword.Password),
                        Email = TxtEmail.Text.Trim(),
                        RoleId = _clientRoleId,
                        BranchId = CmbBranch.SelectedValue as int?
                    };

                    _context.Users.Add(newClient);
                }
                else
                {
                    _user.LastName = TxtLastName.Text.Trim();
                    _user.FirstName = TxtFirstName.Text.Trim();
                    _user.Username = TxtUsername.Text.Trim();
                    _user.Email = TxtEmail.Text.Trim();
                    _user.BranchId = CmbBranch.SelectedValue as int?;

                    if (!string.IsNullOrWhiteSpace(TxtPassword.Password))
                    {
                        _user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(TxtPassword.Password);
                    }
                }

                await _context.SaveChangesAsync(); // Сохранение в БД

                MessageBox.Show("Клиент сохранён", "Успешно",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                _onSaved?.Invoke();
                this.NavigationService?.GoBack();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Ошибка: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
