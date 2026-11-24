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

namespace WpfAppEmployee.Pages.Products
{
    /// <summary>
    /// Логика взаимодействия для ReviewsPage.xaml
    /// </summary>
    public partial class ReviewsPage : Page
    {
        private readonly AppDbContext _context;

        public ReviewsPage()
        {
            InitializeComponent();
            _context = App.ServiceProvider.GetRequiredService<AppDbContext>();
            this.Loaded += ReviewsPage_Loaded;
        }

        private async void ReviewsPage_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadReviewsAsync();
        }

        // Загрузка отзывов из БД
        private async Task LoadReviewsAsync()
        {
            var query = _context.Reviews
                .Include(r => r.Product)
                .Include(r => r.User)
                .OrderByDescending(r => r.CreatedAt)
                .AsQueryable();

            // Непроверенные
            if (ChkOnlyPending.IsChecked == true)
            {
                query = query.Where(r => !r.IsApproved);
            }
            // Поиск по содержаниб
            string search = TxtSearch.Text.Trim().ToLower();
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(r =>
                    r.AuthorName.ToLower().Contains(search) ||
                    r.Content.ToLower().Contains(search) ||
                    (r.Product != null && r.Product.Name.ToLower().Contains(search)));
            }

            var reviews = await query.ToListAsync();
            dgReviews.ItemsSource = reviews;
        }

        // Модерция выделленого отзыва
        private async void BtnToggleApproval_Click(object sender, RoutedEventArgs e)
        {
            if (dgReviews.SelectedItem is not Review selected)
            {
                MessageBox.Show("Выберите отзыв", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            selected.IsApproved = !selected.IsApproved;

            try
            {
                _context.Reviews.Update(selected);
                await _context.SaveChangesAsync();

                string status = selected.IsApproved ? "одобрен" : "снят с одобрения";
                MessageBox.Show($"✅ Отзыв {status}", "Успешно",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                await LoadReviewsAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Ошибка: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Поиск отзыва по его содержанию
        private async void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            await LoadReviewsAsync();
        }
        
        // Отображение только непроверенных
        private async void ChkOnlyPending_Changed(object sender, RoutedEventArgs e)
        {
            await LoadReviewsAsync();
        }

        // Удаление выбранного пользователя
        private async void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (dgReviews.SelectedItem is not Review selected)
            {
                MessageBox.Show("Выберите отзыв для удаления", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show(
                $"Удалить отзыв от \"{selected.AuthorName}\"?\n\n\"{selected.Content}\"",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    _context.Reviews.Remove(selected);
                    await _context.SaveChangesAsync();

                    MessageBox.Show("Отзыв удалён", "Успешно",
                        MessageBoxButton.OK, MessageBoxImage.Information);

                    await LoadReviewsAsync();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"❌ Ошибка удаления: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // Обновление данных
        private async void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            if (btn != null)
            {
                btn.IsEnabled = false;
                btn.Content = "⏳";
            }

            try
            {
                await LoadReviewsAsync();
            }
            finally
            {
                if (btn != null)
                {
                    btn.IsEnabled = true;
                    btn.Content = "🔄 Обновить";
                }
            }
        }
    }
}
