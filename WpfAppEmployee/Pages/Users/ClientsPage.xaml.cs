using Data;
using Microsoft.EntityFrameworkCore;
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

namespace WpfAppEmployee.Pages.Users
{
    /// <summary>
    /// Логика взаимодействия для ClientsPage.xaml
    /// </summary>
    public partial class ClientsPage : Page
    {
        private readonly AppDbContext _context;

        public ClientsPage()
        {
            InitializeComponent();
            _context = App.ServiceProvider.GetRequiredService<AppDbContext>();
            LoadClients();
        }

        // Загрузка всех клиентов и их данных
        private async void LoadClients()
        {
            var clients = await _context.Users
                .Include(u => u.Role)
                .Include(u => u.Branch)
                .Include(u => u.Orders)
                .Where(u => u.Role.Name == "Client")
                .OrderBy(u => u.LastName)
                .ToListAsync();

            dgClients.ItemsSource = clients;
        }

        // Метод поиска пользователя
        private async void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            string searchText = TxtSearch.Text.Trim().ToLower();

            if (string.IsNullOrEmpty(searchText))
            {
                LoadClients();
                return;
            }

            var filtered = await _context.Users
                .Include(u => u.Role)
                .Include(u => u.Branch)
                .Where(u => u.Role.Name == "Client" &&
                           (u.LastName.ToLower().Contains(searchText) ||
                            u.FirstName.ToLower().Contains(searchText) ||
                            u.Username.ToLower().Contains(searchText) ||
                            u.Email.ToLower().Contains(searchText)))
                .OrderBy(u => u.LastName)
                .ToListAsync();

            dgClients.ItemsSource = filtered;
        }

        // Создание нового клиента через окно создания/редактирования данных клиента
        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            var addPage = new AddEditClientWindow(null, _context, () => LoadClients());
            this.NavigationService?.Navigate(addPage);
        }

        // Редактирования данных клиента через окно создания/редактирования данных клиента
        private void BtnEdit_Click(object sender, RoutedEventArgs e)
        {
            if (dgClients.SelectedItem is User selectedClient)
            {
                var editPage = new AddEditClientWindow(selectedClient, _context, () => LoadClients());
                this.NavigationService?.Navigate(editPage);
            }
            else
            {
                MessageBox.Show("Выберите клиента для редактирования", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // Удаление выбранного клиента
        private async void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (dgClients.SelectedItem is not User selectedClient)
            {
                MessageBox.Show("Выберите клиента для удаления", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int orderCount = selectedClient.Orders?.Count ?? 0;
            string warning = orderCount > 0 ? $"\n\n⚠️ У клиента есть заказов: {orderCount}" : "";

            var result = MessageBox.Show(
                $"Удалить клиента {selectedClient.FullName}?" + warning,
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                _context.Users.Remove(selectedClient);
                await _context.SaveChangesAsync();

                MessageBox.Show("Клиент удалён", "Успешно",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                LoadClients();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Ошибка: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
