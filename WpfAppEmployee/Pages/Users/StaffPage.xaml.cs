using Data;
using Microsoft.Extensions.DependencyInjection;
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
using WpfAppEmployee.Pages.Users;
using Microsoft.EntityFrameworkCore;

namespace WpfAppEmployee.Pages.Users
{
    /// <summary>
    /// Логика взаимодействия для StaffPage.xaml
    /// </summary>
    public partial class StaffPage : Page
    {
        private readonly AppDbContext _context;
        private readonly User _currentUser;
        public StaffPage(User currentUser)
        {
            InitializeComponent();
            _currentUser = currentUser;
            _context = App.ServiceProvider.GetRequiredService<AppDbContext>();
            LoadStaff();
        }

        // Загрузка сотрудников
        private async void LoadStaff()
        {
            var staff = await _context.Users.Include(u => u.Role).Include(u => u.Branch).Where(u => u.Role.Name != "Client").OrderBy(u => u.LastName).ToListAsync();
            dgStaff.ItemsSource = staff;
        }

        // Метод поиска пользователя
        private async void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            string searchText = TxtSearch.Text.Trim().ToLower();

            if (string.IsNullOrEmpty(searchText))
            {
                LoadStaff();
                return;
            }

            // Сравнение через запрос по всем возможным столбцам данных
            var filteredStaff = await _context.Users.Include(u => u.Role).Include(u => u.Branch).Where(u => u.Role.Name != "Client" && (u.LastName.ToLower().Contains(searchText) ||
                            u.FirstName.ToLower().Contains(searchText) ||
                            u.Username.ToLower().Contains(searchText) ||
                            u.Email.ToLower().Contains(searchText)))
                .OrderBy(u => u.LastName).ToListAsync();

            dgStaff.ItemsSource = filteredStaff;
        }

        // Создание нового пользоватея через окно добавления\/редактирования пользователя
        private async void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            var addPage = new AddEditEmployeeWindow(_currentUser, null, _context, () => LoadStaff());
            this.NavigationService?.Navigate(addPage);
        }

        // Изменение данных пользоватея через окно добавления\/редактирования пользователя
        private async void BtnEdit_Click(object sender, RoutedEventArgs e)
        {
            if (dgStaff.SelectedItem is User selectedUser)
            {
                var editPage = new AddEditEmployeeWindow(_currentUser, selectedUser, _context, () => LoadStaff());
                this.NavigationService?.Navigate(editPage);
            }
            else
            {
                MessageBox.Show("Выберите сотрудника для редактирования", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // Удаление выбранного сотрудника
        private async void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (dgStaff.SelectedItem is not User selectedUser)
            {
                MessageBox.Show("Выберите сотрудника для удаления", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show(
                $"Вы действительно хотите удалить сотрудника\n{selectedUser.FullName}?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                _context.Users.Remove(selectedUser);
                await _context.SaveChangesAsync();

                await AuditLogger.LogAsync(_context, _currentUser.Id, "УДАЛЕНИЕ_СОТРУДНИКА", "User", $"Удалён сотрудник: {selectedUser.FullName}", true);
                MessageBox.Show("Сотрудник успешно удалён", "Успешно",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                LoadStaff();
            }
            catch (Exception ex)
            {
                await AuditLogger.LogAsync(_context, _currentUser?.Id, "УДАЛЕНИЕ_СОТРУДНИКА", "User", $"Ошибка при удалении: {ex.Message}", false);
                MessageBox.Show($"❌ Ошибка при удалении: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
