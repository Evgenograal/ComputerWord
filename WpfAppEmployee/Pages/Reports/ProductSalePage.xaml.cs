using Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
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

namespace WpfAppEmployee.Pages.Reports
{
    /// <summary>
    /// Логика взаимодействия для ProductSalePage.xaml
    /// </summary>
    public partial class ProductSalePage : Page
    {
        private readonly AppDbContext _context;

        public ProductSalePage()
        {
            InitializeComponent();
            _context = App.ServiceProvider.GetRequiredService<AppDbContext>();
            DpFrom.SelectedDate = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            DpTo.SelectedDate = DateTime.Now;

            LoadCategories();
            LoadData();
        }

        // Загрузка категорий
        private async void LoadCategories()
        {
            var cats = await _context.Categories.ToListAsync();
            CmbCategory.ItemsSource = cats;
            CmbCategory.SelectedIndex = -1;
        }

        // Применениекатегорий
        private async void BtnApply_Click(object sender, RoutedEventArgs e) => await LoadData();

        // Загрузка данных из БД
        private async Task LoadData()
        {
            try
            {
                var allOrders = await _context.Orders.ToListAsync();

                var allOrderItems = await _context.OrderItems.ToListAsync();

                var query = _context.OrderItems
                    .Include(oi => oi.Product)
                    .Include(oi => oi.Order)
                    .Where(oi => oi.Order.Status == "Completed")
                    .AsQueryable();

                if (DpFrom.SelectedDate.HasValue)
                {
                    query = query.Where(oi => oi.Order.CreatedAt >= DpFrom.SelectedDate.Value);
                }

                if (DpTo.SelectedDate.HasValue)
                {
                    query = query.Where(oi => oi.Order.CreatedAt <= DpTo.SelectedDate.Value.AddDays(1).AddSeconds(-1));
                }

                if (CmbCategory.SelectedValue != null)
                {
                    var categoryId = (int)CmbCategory.SelectedValue;
                    query = query.Where(oi => oi.Product.CategoryId == categoryId);
                }

                var items = await query.ToListAsync();

                // Группировка в памяти
                var report = items
                .GroupBy(oi => oi.Product)
                .Select(g => new ProductReportItem
                {
                    ProductName = g.Key?.Name ?? "Товар удалён",
                    QuantitySold = g.Sum(oi => oi.Quantity),
                    TotalRevenue = g.Sum(oi => oi.UnitPrice * oi.Quantity)
                })
                .OrderByDescending(x => x.TotalRevenue)
                .ToList();

                dgProducts.ItemsSource = report;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Экспорт через окно сохранения файла
        private void BtnExport_Click(object sender, RoutedEventArgs e)
        {
            if (dgProducts.ItemsSource == null) return;

            var saveFileDialog = new SaveFileDialog
            {
                Filter = "CSV files (*.csv)|*.csv",
                FileName = $"Products_Report_{DateTime.Now:yyyyMMdd}.csv",
                Title = "Сохранить отчёт по товарам"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    using (var sw = new StreamWriter(saveFileDialog.FileName, false, new UTF8Encoding(true)))
                    {
                        sw.WriteLine("Товар;Кол-во продаж;Выручка");

                        foreach (ProductReportItem item in dgProducts.ItemsSource)
                        {
                            sw.WriteLine($"{item.ProductName};{item.QuantitySold};{item.TotalRevenue:N2}"); // Построчная запись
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

    public class ProductReportItem
    {
        public string ProductName { get; set; }
        public int QuantitySold { get; set; }
        public decimal TotalRevenue { get; set; }
    }
}

