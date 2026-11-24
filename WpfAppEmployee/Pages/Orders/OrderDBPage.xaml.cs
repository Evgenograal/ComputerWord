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
using Microsoft.EntityFrameworkCore;

namespace WpfAppEmployee.Pages.Orders
{
    /// <summary>
    /// Логика взаимодействия для OrderDBPage.xaml
    /// </summary>
    public partial class OrderDBPage : Page
    {
        private readonly AppDbContext _context;

        public OrderDBPage()
        {
            InitializeComponent();
            _context = App.ServiceProvider.GetRequiredService<AppDbContext>();

            this.Loaded += OrderDBPage_Loaded;
        }

        private async void OrderDBPage_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadOrdersAsync();
        }

        // Загрузка заказов из БД
        private async Task LoadOrdersAsync()
        {
            try
            {
                var orders = await _context.Orders
                    .Include(o => o.User)
                    .Include(o => o.Branch)
                    .Include(o => o.Items)
                        .ThenInclude(i => i.Product)
                    .Where(o => o.User != null && o.Branch != null)
                    .OrderByDescending(o => o.CreatedAt)
                    .ToListAsync();

                dgOrders.ItemsSource = orders;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки заказов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Открытие страницы создания товаров
        private void BtnAddOrder_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new AddEditOrderPage());
        }

        // Удаление заказа
        private async void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (dgOrders.SelectedItem is not Order selectedOrder)
            {
                MessageBox.Show("Выберите заказ для удаления", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (selectedOrder.Status == "Completed")
            {
                MessageBox.Show("❌ Нельзя удалить уже выданный заказ", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var res = MessageBox.Show($"Удалить заказ {selectedOrder.Code}?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (res == MessageBoxResult.Yes)
            {
                _context.Orders.Remove(selectedOrder);
                await _context.SaveChangesAsync();
                await LoadOrdersAsync();
            }
        }

        // Изменение статуса выделленого заказа через окно изменение статуса
        private async void BtnChangeStatus_Click(object sender, RoutedEventArgs e)
        {
            if (dgOrders.SelectedItem is not Order selectedOrder)
            {
                MessageBox.Show("Выберите заказ для изменения статуса", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var statusWindow = new ChangeStatusWindow(selectedOrder);
            if (statusWindow.ShowDialog() == true)
            {
                try
                {
                    string oldStatusText = selectedOrder.StatusText;

                    selectedOrder.Status = statusWindow.SelectedStatus;
                    string newStatusText = selectedOrder.StatusText;

                    await _context.SaveChangesAsync();

                    try
                    {
                        _context.AuditLogs.Add(new AuditLog
                        {
                            Timestamp = DateTime.Now,
                            UserId = App.CurrentUserId,
                            Action = "Изменение статуса заказа",
                            EntityType = "Order",
                            Description = $"Заказ #{selectedOrder.Code}: \"{oldStatusText}\" → \"{newStatusText}\"",
                            IsSuccess = true
                        });
                        await _context.SaveChangesAsync();
                    }
                    catch (Exception auditEx)
                    {
                        System.Diagnostics.Debug.WriteLine($"⚠️ Аудит: {auditEx.Message}");
                    }

                    MessageBox.Show($"Статус изменён: \"{newStatusText}\"", "Успешно");
                    await LoadOrdersAsync();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"❌ Ошибка: {ex.Message}", "Ошибка");
                }
            }
        }

        // Логика продления сроков хранения заказа
        private async void BtnExtend_Click(object sender, RoutedEventArgs e)
        {
            if (dgOrders.SelectedItem is not Order selectedOrder)
            {
                MessageBox.Show("Выберите заказ для продления", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            selectedOrder.StorageTime = selectedOrder.StorageTime.AddDays(3); // Добавление 3 дней
            await _context.SaveChangesAsync();

            MessageBox.Show($"Срок хранения заказа {selectedOrder.Code} продлен до {selectedOrder.StorageTime:dd.MM.yyyy}",
                "Успешно", MessageBoxButton.OK, MessageBoxImage.Information);

            await LoadOrdersAsync();
        }
    }
}
