using Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace WpfAppEmployee.Pages.Products
{
    public partial class AddEditProductPage : Page
    {
        private readonly Product _product;
        private readonly AppDbContext _context;
        private readonly ImageBBService _imgbbService;
        private readonly bool _isEdit;

        private string _selectedImagePath;
        private string _currentImageUrl;
        private List<ProductStock> _stockList;
        private readonly ObservableCollection<StockItemViewModel> _stockItems;
        private List<Branch> _allBranches;

        public AddEditProductPage(Product product, AppDbContext context)
        {
            InitializeComponent();
            _product = product;
            _context = context;
            _imgbbService = App.ServiceProvider.GetRequiredService<ImageBBService>();
            _isEdit = product != null;
            _stockItems = new ObservableCollection<StockItemViewModel>();
            dgStocks.ItemsSource = _stockItems;

            if (_isEdit)
            {
                TxtTitle.Text = "Редактировать товар";
                LoadProductData();
                _ = LoadStocksAsync();
            }

            LoadCategories();
        }


        // Загрузка наличия (остатков) товаров по филиалам
        private async Task LoadStocksAsync()
        {
            var branches = await _context.Branches.ToListAsync();

            _stockItems.Clear();

            if (_isEdit && _product != null)
            {
                var existingStocks = await _context.ProductStocks
                    .Where(ps => ps.ProductId == _product.Id)
                    .ToListAsync();

                foreach (var branch in branches)
                {
                    var existing = existingStocks.FirstOrDefault(s => s.BranchId == branch.Id);
                    _stockItems.Add(new StockItemViewModel
                    {
                        BranchId = branch.Id,
                        BranchName = branch.Name,
                        Quantity = existing?.Quantity ?? 0
                    });
                }
            }
            else
            {
                foreach (var branch in branches)
                {
                    _stockItems.Add(new StockItemViewModel
                    {
                        BranchId = branch.Id,
                        BranchName = branch.Name,
                        Quantity = 0
                    });
                }
            }

        }

        // Загрузка категорий товаров
        private async void LoadCategories()
        {
            try
            {
                var categories = await _context.Categories.ToListAsync();
                CmbCategory.ItemsSource = categories;

                if (_isEdit && _product != null)
                {
                    CmbCategory.SelectedValue = _product.CategoryId;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Ошибка загрузки категорий: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Загрузка данных товара (в случае редактирования)
        private async void LoadProductData()
        {
            try
            {
                TxtName.Text = _product.Name;
                TxtSku.Text = _product.Sku;
                TxtPrice.Text = _product.Price.ToString("0.##");
                TxtDescription.Text = _product.Description;
                ChkIsVisible.IsChecked = _product.IsVisible;

                ChkIsProductOfTheDay.IsChecked = _product.IsProductOfTheDay;

                if (!string.IsNullOrEmpty(_product.ImageUrl))
                {
                    _currentImageUrl = _product.ImageUrl;
                    ProductImage.Source = new BitmapImage(new Uri(_product.ImageUrl));
                    BtnRemoveImage.IsEnabled = true;
                }

                var stock = await _context.ProductStocks
                    .Where(ps => ps.ProductId == _product.Id)
                    .SumAsync(ps => ps.Quantity);

                Title = $"Редактировать товар (Остаток: {stock} шт.)";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Ошибка загрузки данных: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Обработчик ввода в поле цены
        private void TxtPrice_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !Regex.IsMatch(e.Text, @"^\d*([.,]\d{0,2})?$");
        }

        // Закрытие страницы с возвратом на предыдущую страницу
        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.GoBack();
        }

        // Выбор локального изображения товара
        private void BtnSelectImage_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Выберите изображение",
                Filter = "Изображения|*.jpg;*.jpeg;*.png;*.gif|Все файлы|*.*",
                FilterIndex = 1
            };

            if (dialog.ShowDialog() == true)
            {
                _selectedImagePath = dialog.FileName;

                try
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(_selectedImagePath);
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();

                    ProductImage.Source = bitmap;
                    BtnUploadImage.IsEnabled = true;
                    TxtUploadStatus.Text = "✅ Изображение выбрано. Нажмите «Загрузить на imgbb»";
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"❌ Ошибка предпросмотра: {ex.Message}", "Ошибка");
                }
            }
        }

        // Загрузка на облачный сервис изображения товара
        private async void BtnUploadImage_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_selectedImagePath))
            {
                MessageBox.Show("Сначала выберите изображение", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            BtnUploadImage.IsEnabled = false;
            TxtUploadStatus.Text = "⏳ Загрузка на imgbb...";

            try
            {
                string imageUrl = await _imgbbService.UploadImageAsync(_selectedImagePath);

                if (!string.IsNullOrEmpty(imageUrl))
                {
                    _currentImageUrl = imageUrl;
                    TxtUploadStatus.Text = $"Загружено: {imageUrl}";
                    BtnRemoveImage.IsEnabled = true;
                    BtnUploadImage.IsEnabled = false;
                }
                else
                {
                    TxtUploadStatus.Text = "❌ Ошибка загрузки на imgbb";
                    BtnUploadImage.IsEnabled = true;
                }
            }
            catch (Exception ex)
            {
                TxtUploadStatus.Text = $"❌ Ошибка: {ex.Message}";
                BtnUploadImage.IsEnabled = true;
            }
        }


        // Удаление изображения товара
        private void BtnRemoveImage_Click(object sender, RoutedEventArgs e)
        {
            ProductImage.Source = null;
            _currentImageUrl = null;
            _selectedImagePath = null;
            BtnUploadImage.IsEnabled = false;
            BtnRemoveImage.IsEnabled = false;
            TxtUploadStatus.Text = "Изображение удалено";
        }

        // Сохранение товара
        private async void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            // Проверка ввода
            if (string.IsNullOrWhiteSpace(TxtName.Text))
            {
                MessageBox.Show("Введите название товара", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtName.Focus();
                return;
            }

            if (CmbCategory.SelectedValue == null)
            {
                MessageBox.Show("Выберите категорию", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!decimal.TryParse(TxtPrice.Text.Replace(',', '.'), out decimal price) || price < 0)
            {
                MessageBox.Show("Введите корректную цену", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                int productId;

                if (!_isEdit) // Случай создания товара - полное создание нового товара
                {
                    var newProduct = new Product
                    {
                        Name = TxtName.Text.Trim(),
                        Sku = string.IsNullOrWhiteSpace(TxtSku.Text) ? null : TxtSku.Text.Trim(),
                        CategoryId = (int)CmbCategory.SelectedValue,
                        Price = price,
                        Description = TxtDescription.Text.Trim(),
                        IsVisible = ChkIsVisible.IsChecked ?? true,
                        IsProductOfTheDay = ChkIsProductOfTheDay.IsChecked ?? false,
                        ImageUrl = _currentImageUrl
                    };

                    _context.Products.Add(newProduct);
                    await _context.SaveChangesAsync();

                    productId = newProduct.Id;

                    _context.PriceHistories.Add(new PriceHistory
                    {
                        ProductId = newProduct.Id,
                        NewPrice = newProduct.Price,
                        ChangedAt = DateTime.Now
                    });
                }
                else // Случай редактирования товара
                {
                    // сохранения цены в истории цен
                    decimal oldPrice = _product.Price;

                    _product.Name = TxtName.Text.Trim();
                    _product.Sku = string.IsNullOrWhiteSpace(TxtSku.Text) ? null : TxtSku.Text.Trim();
                    _product.CategoryId = (int)CmbCategory.SelectedValue;
                    _product.Price = price;
                    _product.Description = TxtDescription.Text.Trim();
                    _product.IsVisible = ChkIsVisible.IsChecked ?? true;
                    _product.IsProductOfTheDay = ChkIsProductOfTheDay.IsChecked ?? false;
                    _product.ImageUrl = _currentImageUrl;

                    await _context.SaveChangesAsync();

                    productId = _product.Id;

                    if (oldPrice != price)
                    {
                        _context.PriceHistories.Add(new PriceHistory
                        {
                            ProductId = _product.Id,
                            NewPrice = price,
                            ChangedAt = DateTime.Now
                        });
                    }
                }

                foreach (var stockItem in _stockItems)
                {
                    var existingStock = await _context.ProductStocks
                        .FirstOrDefaultAsync(ps => ps.ProductId == productId &&
                                                    ps.BranchId == stockItem.BranchId);

                    if (existingStock != null)
                    {
                        existingStock.Quantity = stockItem.Quantity;
                    }
                    else
                    {
                        _context.ProductStocks.Add(new ProductStock
                        {
                            ProductId = productId,
                            BranchId = stockItem.BranchId,
                            Quantity = stockItem.Quantity
                        });
                    }
                }

                await _context.SaveChangesAsync();

                try
                {
                    // Запись события в аудит
                    string action = _isEdit ? "Редактирование продукта" : "Создание продукта";
                    string productName = _isEdit ? _product.Name : TxtName.Text.Trim();
                    string description = _isEdit
                        ? $"Изменён продукт \"{productName}\" (ID: {productId})"
                        : $"Создан продукт \"{productName}\" (ID: {productId}), цена: {price:N2} ₽";

                    _context.AuditLogs.Add(new AuditLog
                    {
                        Timestamp = DateTime.Now,
                        UserId = App.CurrentUserId,
                        Action = action,
                        EntityType = "Product",
                        Description = description,
                        IsSuccess = true
                    });
                    await _context.SaveChangesAsync();
                }
                catch (Exception auditEx)
                {
                    System.Diagnostics.Debug.WriteLine($"⚠️ Аудит не записался: {auditEx.Message}");
                }

                MessageBox.Show("Товар успешно сохранён", "Успешно",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                NavigationService?.GoBack();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Ошибка сохранения: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }

        }
        // Валидатор числовых полей
        private void TextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !System.Text.RegularExpressions.Regex.IsMatch(e.Text, @"^\d+$");
        }
        public class StockItemViewModel
        {
            public int BranchId { get; set; }
            public string BranchName { get; set; }
            public int Quantity { get; set; }
        }
    }
}