using Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using Models;
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
namespace WpfAppEmployee.Pages.Reports
{
    /// <summary>
    /// Логика взаимодействия для UserSalePage.xaml
    /// </summary>
    public partial class UserSalePage : Page
    {
        private readonly AppDbContext _context;

        public UserSalePage()
        {
            InitializeComponent();
            _context = App.ServiceProvider.GetRequiredService<AppDbContext>();
            DpFrom.SelectedDate = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            DpTo.SelectedDate = DateTime.Now;

            LoadData();
        }

        // Применение фильтра отображения сотруников
        private async void BtnApply_Click(object sender, RoutedEventArgs e) => await LoadData();

        // Доавление сотрудников в отчёт
        private async void ChkShowStaff_Changed(object sender, RoutedEventArgs e) => await LoadData();

        // Загрузка данных
        private async Task LoadData()
        {
            // Настройка выбора пользователей
            string[] allowedRoles = ChkShowStaff.IsChecked == true
                ? new[] { "Client", "Manager", "Accountant" }
                : new[] { "Client" };

            var query = _context.Users
                .Where(u => allowedRoles.Contains(u.Role.Name))
                .AsQueryable();

            var users = await query.ToListAsync();

            var reportData = new System.Collections.Generic.List<ClientReportItem>();

            // Запросы на получение данных
            foreach (var user in users)
            {
                var userOrders = await _context.Orders
                    .Where(o => o.UserId == user.Id &&
                                o.Status == "Completed" &&
                                (DpFrom.SelectedDate == null || o.CreatedAt >= DpFrom.SelectedDate.Value) &&
                                (DpTo.SelectedDate == null || o.CreatedAt <= DpTo.SelectedDate.Value.AddDays(1).AddSeconds(-1)))
                    .ToListAsync();

                if (userOrders.Count > 0)
                {
                    reportData.Add(new ClientReportItem
                    {
                        Username = user.Username,
                        FullName = user.FullName,
                        OrdersCount = userOrders.Count,
                        TotalAmount = userOrders.Sum(o => o.TotalAmount)
                    });
                }
            }

            dgClients.ItemsSource = reportData.OrderByDescending(x => x.TotalAmount).ToList();
        }

        // Экспорт через окно сохранения файла
        private void BtnExport_Click(object sender, RoutedEventArgs e)
        {
            if (dgClients.ItemsSource == null) return;

            var saveFileDialog = new SaveFileDialog // Настройка файла
            {
                Filter = "CSV files (*.csv)|*.csv",
                FileName = $"Clients_Report_{DateTime.Now:yyyyMMdd}.csv",
                Title = "Сохранить отчёт по клиентам"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    using (var sw = new StreamWriter(saveFileDialog.FileName, false, new UTF8Encoding(true)))
                    {
                        sw.WriteLine("Никнейм;ФИО;Кол-во заказов;Общая сумма");
                        foreach (ClientReportItem client in dgClients.ItemsSource)
                        {
                            sw.WriteLine($"{client.Username};{client.FullName};{client.OrdersCount};{client.TotalAmount:N2}"); // Построчная запись
                        }
                    }
                    MessageBox.Show("Отчёт успешно сохранён!", "Успех");
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка сохранения: {ex.Message}");
                }
            }
        }
    }

    public class ClientReportItem
    {
        public string Username { get; set; }
        public string FullName { get; set; }
        public int OrdersCount { get; set; }
        public decimal TotalAmount { get; set; }
    }
}
