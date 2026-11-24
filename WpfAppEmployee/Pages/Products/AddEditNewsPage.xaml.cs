using Data;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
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

namespace WpfAppEmployee.Pages.Products
{
    /// <summary>
    /// Логика взаимодействия для AddEditNewsPage.xaml
    /// </summary>
    public partial class AddEditNewsPage : Page
    {
        private readonly News _news;
        private readonly AppDbContext _context;
        private readonly ImageBBService _imgbbService;
        private readonly bool _isEdit;

        private string _selectedImagePath;
        private string _currentImageUrl;

        public AddEditNewsPage(News news, AppDbContext context)
        {
            InitializeComponent();
            _news = news;
            _context = context;
            _imgbbService = App.ServiceProvider.GetRequiredService<ImageBBService>();
            _isEdit = news != null;

            if (_isEdit)
            {
                TxtTitle.Text = "Редактировать новость";
                LoadNewsData();
            }
            else
            {
                DpPublishedAt.SelectedDate = DateTime.Now;
            }
        }

        // Загрузка данных новости из БД
        private void LoadNewsData()
        {
            TxtNewsTitle.Text = _news.Title;
            TxtContent.Text = _news.Content;
            ChkIsPublished.IsChecked = _news.IsPublished;
            DpPublishedAt.SelectedDate = _news.PublishedAt;

            if (!string.IsNullOrEmpty(_news.ImageUrl))
            {
                _currentImageUrl = _news.ImageUrl;
                NewsImage.Source = new BitmapImage(new Uri(_news.ImageUrl));
                BtnRemoveImage.IsEnabled = true;
            }
        }

        // Выбор локального файла изображения новости
        private void BtnSelectImage_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog { Filter = "Images|*.jpg;*.jpeg;*.png;*.gif|All|*.*" };
            if (dialog.ShowDialog() == true)
            {
                _selectedImagePath = dialog.FileName;
                try
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit(); bitmap.UriSource = new Uri(_selectedImagePath);
                    bitmap.CacheOption = BitmapCacheOption.OnLoad; bitmap.EndInit();
                    NewsImage.Source = bitmap;
                    BtnUploadImage.IsEnabled = true;
                    TxtUploadStatus.Text = "✅ Выбрано. Нажмите «Загрузить»";
                }
                catch { MessageBox.Show("Ошибка предпросмотра", "Ошибка"); }
            }
        }

        //  Загрузка на облачный сервис изображение новости
        private async void BtnUploadImage_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_selectedImagePath)) return;
            BtnUploadImage.IsEnabled = false; TxtUploadStatus.Text = "⏳ Загрузка...";
            try
            {
                string url = await _imgbbService.UploadImageAsync(_selectedImagePath);
                if (!string.IsNullOrEmpty(url))
                {
                    _currentImageUrl = url;
                    TxtUploadStatus.Text = "Загружено!";
                    BtnRemoveImage.IsEnabled = true;
                    BtnUploadImage.IsEnabled = false;
                }
                else
                {
                    TxtUploadStatus.Text = "❌ Ошибка загрузки";
                    BtnUploadImage.IsEnabled = true;
                }
            }
            catch (Exception ex) { TxtUploadStatus.Text = $"❌ {ex.Message}"; BtnUploadImage.IsEnabled = true; }
        }

        // Удаление изображения новости
        private void BtnRemoveImage_Click(object sender, RoutedEventArgs e)
        {
            NewsImage.Source = null; _currentImageUrl = null; _selectedImagePath = null;
            BtnUploadImage.IsEnabled = false; BtnRemoveImage.IsEnabled = false;
            TxtUploadStatus.Text = "";
        }

        // Закрытие страницы добавления/редактирования новости и возврат на страницу новостей и товаров дня 
        private void BtnCancel_Click(object sender, RoutedEventArgs e) => NavigationService?.GoBack();

        private async void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtNewsTitle.Text))
            { MessageBox.Show("Введите заголовок", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (string.IsNullOrWhiteSpace(TxtContent.Text))
            { MessageBox.Show("Введите содержание", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            try
            {
                if (!_isEdit)
                {
                    var newNews = new News
                    {
                        Title = TxtNewsTitle.Text.Trim(),
                        Content = TxtContent.Text.Trim(),
                        ImageUrl = _currentImageUrl,
                        IsPublished = ChkIsPublished.IsChecked ?? false,
                        PublishedAt = DpPublishedAt.SelectedDate ?? DateTime.Now
                    };
                    _context.News.Add(newNews);
                }
                else
                {
                    _news.Title = TxtNewsTitle.Text.Trim();
                    _news.Content = TxtContent.Text.Trim();
                    _news.ImageUrl = _currentImageUrl;
                    _news.IsPublished = ChkIsPublished.IsChecked ?? false;
                    _news.PublishedAt = DpPublishedAt.SelectedDate ?? DateTime.Now;
                }

                await _context.SaveChangesAsync();
                MessageBox.Show("Новость сохранена", "Успешно", MessageBoxButton.OK, MessageBoxImage.Information);
                NavigationService?.GoBack();
            }
            catch (Exception ex)
            { MessageBox.Show($"❌ Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error); }
        }
    }
        
}
