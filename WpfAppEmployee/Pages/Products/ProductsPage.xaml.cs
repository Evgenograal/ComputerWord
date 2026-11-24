using Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using WpfAppEmployee.Pages.Products;

namespace WpfAppEmployee.Pages
{
    public partial class ProductsPage : Page
    {
        private readonly AppDbContext _context;

        public ProductsPage()
        {
            InitializeComponent();
            _context = App.ServiceProvider.GetRequiredService<AppDbContext>();
            LoadCategories();
            _ = LoadProductsAsync();
        }

        //Загрузка категорий
        private async void LoadCategories()
        {
            var categories = await _context.Categories.ToListAsync();
            CmbCategory.ItemsSource = categories;
            CmbCategory.DisplayMemberPath = "Name";
            CmbCategory.SelectedValuePath = "Id";
        }

        // Загрузка данных товаров
        private async Task LoadProductsAsync()
        {
            var products = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Stocks)
                .ToListAsync();

            foreach (var product in products)
            {
                product.TotalStockQuantity = product.Stocks?.Sum(s => s.Quantity) ?? 0;
            }

            var filtered = products.AsQueryable();

            if (CmbCategory.SelectedValue != null)
            {
                int categoryId = (int)CmbCategory.SelectedValue;
                filtered = filtered.Where(p => p.CategoryId == categoryId);
            }

            string search = TxtSearch.Text.Trim().ToLower();
            if (!string.IsNullOrEmpty(search))
            {
                filtered = filtered.Where(p => p.Name.ToLower().Contains(search));
            }

            dgProducts.ItemsSource = filtered.ToList();
        }

        // Поиск по названию товара
        private async void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            await LoadProductsAsync();
        }

        // Применение выбора категорий
        private async void CmbCategory_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            await LoadProductsAsync();
        }

        // Отрытие страницы создания/редактирования товара
        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new AddEditProductPage(null, _context));
        }


        // Отрытие страницы создания/редактирования товара
        private void BtnEdit_Click(object sender, RoutedEventArgs e)
        {
            if (dgProducts.SelectedItem is Product selected)
            {
                NavigationService?.Navigate(new AddEditProductPage(selected, _context));
            }
            else
            {
                MessageBox.Show("Выберите товар", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // Удаление выделленого товара
        private async void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (dgProducts.SelectedItem is not Product selected)
            {
                MessageBox.Show("Выберите товар", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show($"Удалить товар \"{selected.Name}\"?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                _context.Products.Remove(selected);
                await _context.SaveChangesAsync();
                await LoadProductsAsync();
            }
        }

        // Обновление списка товаров
        private async void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Button;
            string originalContent = btn?.Content?.ToString();

            if (btn != null)
            {
                btn.IsEnabled = false;
                btn.Content = "⏳";
            }

            try
            {
                await LoadProductsAsync();
            }
            finally
            {
                if (btn != null)
                {
                    btn.IsEnabled = true;
                    btn.Content = originalContent ?? "🔄 Обновить";
                }
            }
        }
    }
}