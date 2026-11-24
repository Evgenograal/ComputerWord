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

namespace WpfAppEmployee.Pages.Users
{
    /// <summary>
    /// Логика взаимодействия для AuditLogPage.xaml
    /// </summary>
    public partial class AuditLogPage : Page
    {
        private readonly AppDbContext _context;

        public AuditLogPage()
        {
            InitializeComponent();
            _context = App.ServiceProvider.GetRequiredService<AppDbContext>();

            DpFrom.SelectedDate = DateTime.Now.AddDays(-30);
            DpTo.SelectedDate = DateTime.Now;

            LoadLogs();
        }

        // Загружаем событий из таблицы аудита
        private async void LoadLogs()
        {
            var query = _context.AuditLogs.Include(l => l.User).AsQueryable();

            if (DpFrom.SelectedDate.HasValue)
                query = query.Where(l => l.Timestamp >= DpFrom.SelectedDate.Value.Date);

            if (DpTo.SelectedDate.HasValue)
                query = query.Where(l => l.Timestamp <= DpTo.SelectedDate.Value.Date.AddDays(1).AddTicks(-1));

            string filter = TxtFilterAction.Text.Trim().ToLower();
            if (!string.IsNullOrEmpty(filter))
                query = query.Where(l => l.Action.ToLower().Contains(filter) || (l.Description != null && l.Description.ToLower().Contains(filter)));

            var logs = await query.OrderByDescending(l => l.Timestamp).ToListAsync();

            dgAudit.ItemsSource = logs;
        }

        // Фильтрация событий аудита по поиску
        private void TxtFilter_TextChanged(object sender, TextChangedEventArgs e) => LoadLogs();
        // Обновление таблицы
        private void BtnRefresh_Click(object sender, RoutedEventArgs e) => LoadLogs();

        // Логика экспорта журнала аудита 
        private void BtnExport_Click(object sender, RoutedEventArgs e)
        {
            if (dgAudit.ItemsSource == null)
            {
                MessageBox.Show("Нет данных для экспорта", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var saveFileDialog = new SaveFileDialog // Создаём шаблон для окна сохранения файла
            {
                Filter = "CSV files (*.csv)|*.csv",
                FileName = $"AuditLog_{DateTime.Now:yyyyMMdd_HHmmss}.csv",
                Title = "Экспорт журнала аудита",
                DefaultExt = ".csv"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    using (var sw = new StreamWriter(saveFileDialog.FileName, false, new UTF8Encoding(true)))
                    {
                        sw.WriteLine("Дата и время;Пользователь;Действие;Сущность;Описание;Статус");

                        foreach (Models.AuditLog log in dgAudit.ItemsSource)
                        {
                            string username = log.User?.Username ?? "Система";
                            string status = log.IsSuccess ? "Успешно" : "Ошибка";

                            string description = log.Description?.Replace(";", ",") ?? "";

                            sw.WriteLine($"{log.Timestamp:dd.MM.yyyy HH:mm};{username};{log.Action};{log.EntityType};{description};{status}"); // Построчная запись событий
                        }
                    }

                    string fullPath = System.IO.Path.GetFullPath(saveFileDialog.FileName);
                    MessageBox.Show($"Журнал аудита успешно экспортирован!\n\nФайл сохранён:\n{fullPath}",
                        "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"❌ Ошибка при экспорте:\n{ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}
