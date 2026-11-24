using Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Models;
using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace WpfAppEmployee.Pages.Products
{
    public partial class NewsSettingsPage : Page
    {
        private readonly AppDbContext _context;

        public NewsSettingsPage()
        {
            InitializeComponent();
            _context = App.ServiceProvider.GetRequiredService<AppDbContext>();

            this.Loaded += NewsSettingsPage_Loaded;
        }

        private async void NewsSettingsPage_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadDataAsync();
        }

        // Загрузка данных новотей и товаров дня из БД
        private async Task LoadDataAsync()
        {
            try
            {
                Debug.WriteLine("🔍 Загрузка новостей...");

                var news = await _context.News
                    .OrderByDescending(n => n.PublishedAt)
                    .ToListAsync();

                Debug.WriteLine($"📰 Найдено новостей в БД: {news.Count}");
                foreach (var n in news)
                    Debug.WriteLine($"   - [{n.Id}] {n.Title} | Pub: {n.IsPublished}");

                dgNews.ItemsSource = null;
                dgNews.ItemsSource = news;
                Debug.WriteLine("✅ dgNews.ItemsSource установлен");

                Debug.WriteLine("🔍 Загрузка товаров дня...");
                var daily = await _context.Products
                    .Where(p => p.IsProductOfTheDay)
                    .ToListAsync();

                Debug.WriteLine($"🌟 Найдено товаров дня: {daily.Count}");

                dgDailyProducts.ItemsSource = null;
                dgDailyProducts.ItemsSource = daily;
                Debug.WriteLine("✅ dgDailyProducts.ItemsSource установлен");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ КРИТИЧЕСКАЯ ОШИБКА: {ex.Message}");
                if (ex.InnerException != null)
                    Debug.WriteLine($"   Inner: {ex.InnerException.Message}");

                MessageBox.Show($"Ошибка загрузки: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Открытие страницы создания новости
        private void BtnAddNews_Click(object sender, RoutedEventArgs e)
            => NavigationService?.Navigate(new AddEditNewsPage(null, _context));

        // Открытие страницы редактирования новости
        private void BtnEditNews_Click(object sender, RoutedEventArgs e)
        {
            if (dgNews.SelectedItem is News selected)
                NavigationService?.Navigate(new AddEditNewsPage(selected, _context));
            else
                MessageBox.Show("Выберите новость", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        // Удаление ыфделенной новости
        private async void BtnDeleteNews_Click(object sender, RoutedEventArgs e)
        {
            if (dgNews.SelectedItem is not News selected)
            {
                MessageBox.Show("Выберите новость", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var res = MessageBox.Show($"Удалить \"{selected.Title}\"?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (res == MessageBoxResult.Yes)
            {
                _context.News.Remove(selected);
                await _context.SaveChangesAsync();
                await LoadDataAsync();
            }
        }

        // Отрытие страницы товаров
        private void BtnAddDaily_Click(object sender, RoutedEventArgs e)
            => NavigationService?.Navigate(new ProductsPage());

        // Открытие страницы редактирования выбраннго товара дня
        private void BtnEditDaily_Click(object sender, RoutedEventArgs e)
        {
            if (dgDailyProducts.SelectedItem is Product selected)
                NavigationService?.Navigate(new AddEditProductPage(selected, _context));
            else
                MessageBox.Show("Выберите товар", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        // Удаление выделленного товара из товаров дня
        private async void BtnDeleteDaily_Click(object sender, RoutedEventArgs e)
        {
            if (dgDailyProducts.SelectedItem is not Product selected)
            {
                MessageBox.Show("Выберите товар", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            var res = MessageBox.Show($"Убрать \"{selected.Name}\" из товаров дня?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (res == MessageBoxResult.Yes)
            {
                selected.IsProductOfTheDay = false;
                await _context.SaveChangesAsync();
                await LoadDataAsync();
            }
        }
    }
}