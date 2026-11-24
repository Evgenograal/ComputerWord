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
using Microsoft.EntityFrameworkCore;
using System.Windows.Shapes;
using Microsoft.Extensions.DependencyInjection;

namespace WpfAppEmployee.Pages
{
    /// <summary>
    /// Логика взаимодействия для ProfilePage.xaml
    /// </summary>
    public partial class ProfilePage : Page
    {
        private readonly User _currentUser;
        private readonly AppDbContext _context;

        public ProfilePage(User user, AppDbContext context)
        {
            InitializeComponent();
            _currentUser = user;
            _context = context;
            LoadData();
        }

        // Загрузка даанных текущего пользователя из БД
        private async void LoadData()
        {
            if (_currentUser != null)
            {

                TxtFirstName.Text = _currentUser.FirstName ?? "Не указано";
                TxtLastName.Text = _currentUser.LastName ?? "Не указано";

                TxtLogin.Text = _currentUser.Username;
                TxtRole.Text = _currentUser.Role?.Name ?? "Нет роли";
                TxtEmail.Text = _currentUser.Email ?? "Нет Email";

                if (_currentUser.BranchId.HasValue)
                {
                    var branch = await _context.Branches
                        .FirstOrDefaultAsync(b => b.Id == _currentUser.BranchId.Value);
                    TxtBranch.Text = branch?.Name ?? "Филиал не найден";
                }
                else
                {
                    TxtBranch.Text = "Не назначен";
                }
            }
        }

        // Метод, который изменяет пароль через вызов окна смены пароля
        private void BtnChangePassword_Click(object sender, RoutedEventArgs e)
        {
            var context = App.ServiceProvider.GetRequiredService<AppDbContext>();

            var window = new ChangePassword(_currentUser, context);

            if (window.ShowDialog() == true) 
            {
                MessageBox.Show("Пароль успешно изменён");
            }
        }
    }
}
