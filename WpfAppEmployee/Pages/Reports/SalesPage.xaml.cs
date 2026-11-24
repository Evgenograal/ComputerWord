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
    /// Логика взаимодействия для SalesPage.xaml
    /// </summary>
    public partial class SalesPage : Page
    {
        private readonly AppDbContext _context;

        public SalesPage()
        {
            InitializeComponent();
            _context = App.ServiceProvider.GetRequiredService<AppDbContext>();

            DpFrom.SelectedDate = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            DpTo.SelectedDate = DateTime.Now;

            LoadBranches();
            LoadData();
        }

        // Загрузка филиалов
        private async void LoadBranches()
        {
            var branches = await _context.Branches.ToListAsync();
            CmbBranch.ItemsSource = branches;
            CmbBranch.SelectedIndex = -1;
        }

        // Применение выбора филиала
        private async void BtnApply_Click(object sender, RoutedEventArgs e) => await LoadData();

        // Загрузка данных из БД
        private async Task LoadData()
        {
            var query = _context.Orders
            .Include(o => o.User)
            .Include(o => o.Branch)
            .Where(o => o.Status == "Completed")
            .AsQueryable();

            if (DpFrom.SelectedDate.HasValue)
                query = query.Where(o => o.CreatedAt >= DpFrom.SelectedDate.Value);
            if (DpTo.SelectedDate.HasValue)
                query = query.Where(o => o.CreatedAt <= DpTo.SelectedDate.Value.AddDays(1).AddSeconds(-1));
            if (CmbBranch.SelectedValue != null)
                query = query.Where(o => o.BranchId == (int)CmbBranch.SelectedValue);

            var result = await query.OrderByDescending(o => o.CreatedAt).ToListAsync();
            dgSales.ItemsSource = result;

            decimal total = result.Sum(o => o.TotalAmount);
            TxtTotalSales.Text = $"Итого: {total:N2} ₽";
        }

        // Экспорт через окно сохранения файла
        private void BtnExport_Click(object sender, RoutedEventArgs e)
        {
            if (dgSales.ItemsSource == null)
            {
                MessageBox.Show("Нет данных для экспорта", "Внимание");
                return;
            }

            var saveFileDialog = new SaveFileDialog // Настройка файла
            {
                Filter = "CSV files (*.csv)|*.csv|Excel files (*.xlsx)|*.xlsx",
                FileName = $"Sales_Report_{DateTime.Now:yyyyMMdd}.csv",
                Title = "Сохранить отчёт по продажам"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    using (var sw = new StreamWriter(saveFileDialog.FileName, false, new UTF8Encoding(true)))
                    {
                        sw.WriteLine("Дата;Номер заказа;Клиент;Сумма");

                        foreach (Models.Order order in dgSales.ItemsSource)
                        {
                            sw.WriteLine($"{order.CreatedAt:dd.MM.yyyy};{order.Code};{order.User?.FullName};{order.TotalAmount:N2}"); // Построчная запись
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
}
