using Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Models;
using System;
using System.Collections.Generic;
using System.Globalization;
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

namespace WpfAppEmployee.Pages
{
    /// <summary>
    /// Логика взаимодействия для DashboardPage.xaml
    /// </summary>
    public partial class DashboardPage : Page
    {
        private readonly AppDbContext _context;
        private User _currentUser;

        public DashboardPage()
        {
            InitializeComponent();
            _context = App.ServiceProvider.GetRequiredService<AppDbContext>();
            this.Loaded += MainPage_Loaded;
        }

        // Метод для правильной инициализации загрузки данных пользователя и загрузке данных по ролям
        private async void MainPage_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadUserDataAsync();
            await LoadRoleSpecificDataAsync();
        }

        // Загрузка данных пользователя
        private async Task LoadUserDataAsync()
        {
            if (App.CurrentUserId.HasValue)
            {
                _currentUser = await _context.Users
                    .Include(u => u.Role)
                    .Include(u => u.Branch)
                    .FirstOrDefaultAsync(u => u.Id == App.CurrentUserId.Value);

                if (_currentUser != null)
                {
                    int hour = DateTime.Now.Hour;
                    string greeting = hour switch
                    {
                        >= 5 and < 12 => "Доброе утро",
                        >= 12 and < 17 => "Добрый день",
                        >= 17 and < 23 => "Добрый вечер",
                        _ => "Доброй ночи"
                    };

                    TxtGreeting.Text = $"{greeting},";
                    TxtUserName.Text = _currentUser.FullName;
                    TxtUserRole.Text = $"{_currentUser.Role?.Name} • {_currentUser.Branch?.Name}";
                }
            }
        }

        // Спецификация разделения по ролям
        private async Task LoadRoleSpecificDataAsync()
        {
            AdminSection.Visibility = Visibility.Collapsed;
            ManagerSection.Visibility = Visibility.Collapsed;
            AccountantSection.Visibility = Visibility.Collapsed;

            if (_currentUser == null) return;

            string roleName = _currentUser.Role?.Name;

            if (roleName == "Admin")
            {
                AdminSection.Visibility = Visibility.Visible;
                await LoadAdminDataAsync();
            }
            else if (roleName == "Manager")
            {
                ManagerSection.Visibility = Visibility.Visible;
                await LoadManagerDataAsync();
            }
            else if (roleName == "Accountant")
            {
                AccountantSection.Visibility = Visibility.Visible;
                await LoadAccountantDataAsync();
            }
        }

        // Загрузка данных для администратора
        private async Task LoadAdminDataAsync()
        {
            // Пользователи системы
            TxtAdminUsers.Text = (await _context.Users.CountAsync()).ToString();
            // Общее количество заказов
            TxtAdminOrders.Text = (await _context.Orders.CountAsync()).ToString();
            // Запрос на общую выручку завершённых товаров
            TxtAdminRevenue.Text = (await _context.Orders
                .Where(o => o.Status == "Completed")
                .SumAsync(o => o.TotalAmount)).ToString("N0") + " ₽";
            TxtAdminProducts.Text = (await _context.Products.CountAsync()).ToString();

            // Последние 10 событий аудита
            var recentAudit = await _context.AuditLogs
                .Include(a => a.User)
                .OrderByDescending(a => a.Timestamp)
                .Take(10)
                .ToListAsync();
            dgAdminAudit.ItemsSource = recentAudit;
        }

        // Загрузка данных для менеджера по его месту работы (филиала)
        private async Task LoadManagerDataAsync()
        {
            int branchId = _currentUser.BranchId ?? 0;
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);

            TxtManagerTodayOrders.Text = (await _context.Orders
                .CountAsync(o => o.BranchId == branchId &&
                                 o.CreatedAt >= today &&
                                 o.CreatedAt < tomorrow)).ToString();

            TxtManagerExpired.Text = (await _context.Orders
                .CountAsync(o => o.BranchId == branchId &&
                                 o.StorageTime < DateTime.Now &&
                                 o.Status != "Completed")).ToString();

            TxtManagerLowStock.Text = (await _context.ProductStocks
                .CountAsync(ps => ps.BranchId == branchId && ps.Quantity < 5)).ToString();

            var recentOrders = await _context.Orders
                .Include(o => o.User)
                .Where(o => o.BranchId == branchId)
                .OrderByDescending(o => o.CreatedAt)
                .Take(10)
                .ToListAsync();

            dgManagerOrders.ItemsSource = recentOrders;
        }

        // Загрузка данных для бухгалетра
        private async Task LoadAccountantDataAsync()
        {
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);
            var monthStart = new DateTime(today.Year, today.Month, 1);

            var todayOrders = await _context.Orders
                .Where(o => o.Status == "Completed" &&
                            o.CreatedAt >= today &&
                            o.CreatedAt < tomorrow)
                .ToListAsync();

            var monthOrders = await _context.Orders
                .Where(o => o.Status == "Completed" && o.CreatedAt >= monthStart)
                .ToListAsync();

            // Выручка за сегодня
            decimal todayRevenue = todayOrders.Sum(o => o.TotalAmount);
            TxtAccountantToday.Text = todayRevenue.ToString("N2") + " ₽";

            // Выручка за месяц
            decimal monthRevenue = monthOrders.Sum(o => o.TotalAmount);
            TxtAccountantMonth.Text = monthRevenue.ToString("N2") + " ₽";

            // Средний чек
            decimal avgCheck = monthOrders.Any()
                ? monthOrders.Average(o => o.TotalAmount)
                : 0;
            TxtAccountantAvg.Text = avgCheck.ToString("N2") + " ₽";

            // Топ товаров
            var orderItems = await _context.OrderItems
                .Include(oi => oi.Product)
                .Include(oi => oi.Order)
                .Where(oi => oi.Order.Status == "Completed")
                .ToListAsync();

            // Группировка и счёт вручную с конвертацией
            var topProducts = orderItems
                .GroupBy(oi => oi.Product)
                .Select(g =>
                {
                    // Конвертация UnitPrice в decimal
                    decimal ParsePrice(dynamic price)
                    {
                        if (price is decimal d) return d;
                        if (price is string s && decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var result))
                            return result;
                        return 0;
                    }

                    var quantity = g.Sum(oi => oi.Quantity);
                    var revenue = g.Sum(oi => ParsePrice(oi.UnitPrice) * oi.Quantity);

                    return new
                    {
                        ProductName = g.Key?.Name ?? "Товар удалён",
                        QuantitySold = quantity,
                        TotalRevenue = revenue
                    };
                })
                .OrderByDescending(x => x.TotalRevenue)
                .Take(5)
                .ToList();

            // Ранжируем
            var rankedProducts = topProducts.Select((p, i) => new
            {
                Rank = i + 1,
                p.ProductName,
                p.QuantitySold,
                p.TotalRevenue
            }).ToList();

            dgAccountantTopProducts.ItemsSource = rankedProducts;
        }

        // Быстрые ссылки администратора
        private void BtnAdminUsers_Click(object sender, RoutedEventArgs e)
            => NavigationService?.Navigate(new Pages.Users.StaffPage(_currentUser));
        private void BtnAdminSettings_Click(object sender, RoutedEventArgs e)
            => NavigationService?.Navigate(new SystemStatusPage(_currentUser));


        // Быстрые ссылки менеджера
        private void BtnManagerCreateOrder_Click(object sender, RoutedEventArgs e)
            => NavigationService?.Navigate(new Pages.Orders.AddEditOrderPage());
        
        private void BtnManagerOrders_Click(object sender, RoutedEventArgs e)
            => NavigationService?.Navigate(new Pages.Orders.OrderDBPage());
        private void BtnManagerClients_Click(object sender, RoutedEventArgs e)
            => NavigationService?.Navigate(new Pages.Users.ClientsPage());


        // Быстрые ссылки бухгалтера
        private void BtnAccountantProductsReport_Click(object sender, RoutedEventArgs e)
            => NavigationService?.Navigate(new Pages.Reports.ProductSalePage());
        private void BtnAccountantSalesReport_Click(object sender, RoutedEventArgs e)
            => NavigationService?.Navigate(new Pages.Reports.SalesPage());

        private void BtnAccountantClientsReport_Click(object sender, RoutedEventArgs e)
            => NavigationService?.Navigate(new Pages.Reports.UserSalePage());

    }
}
