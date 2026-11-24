using Data;
using Models;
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
using Microsoft.EntityFrameworkCore;
using WpfAppEmployee.Pages.Users;

namespace WpfAppEmployee.Pages.Users
{
    /// <summary>
    /// Логика взаимодействия для AddEditEmployeeWindow.xaml
    /// </summary>
    public partial class AddEditEmployeeWindow : Page
    {
        private readonly User _user;
        private readonly User _currentUser;
        private readonly AppDbContext _context;
        private readonly bool _isEdit;
        private readonly Action _onSaved;

        public AddEditEmployeeWindow(User currentUser, User user, AppDbContext context, Action onSaved = null)
        {
            InitializeComponent();
            _currentUser = currentUser;
            _user = user;
            _context = context;
            _onSaved = onSaved;
            _isEdit = user != null;

            if (_isEdit)
            {
                TxtTitle.Text = "Редактировать сотрудника";
                TxtPasswordHint.Visibility = Visibility.Visible;
                LoadUserData();
            }

            LoadComboBoxes();
        }

        //Настройка полей ввода (загрузка ролей и фииалов для присваивания сотруднику)
        private async void LoadComboBoxes()
        {
            var roles = await _context.Roles
                .Where(r => r.Name != "Client") // Все роли кроме клиента
                .ToListAsync();
            CmbRole.ItemsSource = roles;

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

            CmbRole.SelectedValue = _user.RoleId;
            CmbBranch.SelectedValue = _user.BranchId;
        }

        // Отемна и возврат назад
        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.NavigationService?.GoBack();
        }

        // Сохранение сотрудника
        private async void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            // Валидация данных
            if (string.IsNullOrWhiteSpace(TxtLastName.Text))
            {
                MessageBox.Show("Введите фамилию", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtLastName.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(TxtFirstName.Text))
            {
                MessageBox.Show("Введите имя", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtFirstName.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(TxtUsername.Text))
            {
                MessageBox.Show("Введите логин", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtUsername.Focus();
                return;
            }

            if (CmbRole.SelectedItem == null)
            {
                MessageBox.Show("Выберите роль", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                if (!_isEdit)
                {
                    // Проверка наличия пароля
                    if (string.IsNullOrWhiteSpace(TxtPassword.Password))
                    {
                        MessageBox.Show("Введите пароль", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                        TxtPassword.Focus();
                        return;
                    }
                    // Проверка уникальности логина
                    if (await _context.Users.AnyAsync(u => u.Username == TxtUsername.Text))
                    {
                        MessageBox.Show("Пользователь с таким логином уже существует", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Warning);
                        TxtUsername.Focus();
                        return;
                    }
                    // Само создание по заполненным полям ввода
                    var newUser = new User
                    {
                        LastName = TxtLastName.Text.Trim(),
                        FirstName = TxtFirstName.Text.Trim(),
                        Username = TxtUsername.Text.Trim(),
                        PasswordHash = BCrypt.Net.BCrypt.HashPassword(TxtPassword.Password),
                        Email = TxtEmail.Text.Trim(),
                        RoleId = (int)CmbRole.SelectedValue,
                        BranchId = (int?)CmbBranch.SelectedValue
                    };

                    _context.Users.Add(newUser);
                }
                else
                {
                    _user.LastName = TxtLastName.Text.Trim();
                    _user.FirstName = TxtFirstName.Text.Trim();
                    _user.Username = TxtUsername.Text.Trim();
                    _user.Email = TxtEmail.Text.Trim();
                    _user.RoleId = (int)CmbRole.SelectedValue;
                    _user.BranchId = (int?)CmbBranch.SelectedValue;

                    if (!string.IsNullOrWhiteSpace(TxtPassword.Password))
                    {
                        _user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(TxtPassword.Password); // хеширование кода
                    }
                }

                await _context.SaveChangesAsync(); // Сохранение в БД

                // Запись события в аудит
                string action = _isEdit ? "РЕДАКТИРОВАНИЕ_СОТРУДНИКА" : "СОЗДАНИЕ_СОТРУДНИКА";
                string targetName = _isEdit ? _user.FullName : $"{TxtLastName.Text} {TxtFirstName.Text}".Trim();

                await AuditLogger.LogAsync(
                    context: _context,
                    userId: _currentUser?.Id,
                    action: action,                     
                    entityType: "User",                 
                    description: $"{action}: {targetName}", 
                    isSuccess: true                     
                );

                MessageBox.Show("Сотрудник успешно сохранён", "Успешно",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                _onSaved?.Invoke();
                this.NavigationService?.GoBack();
            }
            catch (Exception ex)
            {
                await AuditLogger.LogAsync(
                    context: _context,
                    userId: _currentUser?.Id,
                    action: _isEdit ? "ОШИБКА_РЕДАКТИРОВАНИЯ" : "ОШИБКА_СОЗДАНИЯ",
                    entityType: "User",
                    description: $"Ошибка: {ex.Message}",
                    isSuccess: false
                );

                MessageBox.Show($"❌ Ошибка: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
