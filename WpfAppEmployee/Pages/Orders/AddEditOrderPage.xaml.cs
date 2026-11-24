using Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Models;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace WpfAppEmployee.Pages.Orders
{
    public partial class AddEditOrderPage : Page
    {
        private readonly AppDbContext _context;
        private readonly ObservableCollection<OrderItemViewModel> _items;

        public AddEditOrderPage()
        {
            InitializeComponent();
            _context = App.ServiceProvider.GetRequiredService<AppDbContext>();
            _items = new ObservableCollection<OrderItemViewModel>();
            dgOrderItems.ItemsSource = _items;

            this.Loaded += AddEditOrderPage_Loaded;
        }

        private async void AddEditOrderPage_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadDataAsync();
        }

        // Загрузка данных заказа
        private async Task LoadDataAsync()
        {
            var users = await _context.Users.ToListAsync();
            CmbUser.ItemsSource = users;

            var branches = await _context.Branches.ToListAsync();
            CmbBranch.ItemsSource = branches;

            var products = await _context.Products.Where(p => p.IsVisible).ToListAsync();
            CmbProduct.ItemsSource = products;

            if (CmbBranch.Items.Count > 0) CmbBranch.SelectedIndex = 0;
            if (CmbStatus.Items.Count > 0) CmbStatus.SelectedIndex = 0;
        }

        // Отображение количества товаров заказа
        private void TxtQuantity_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !System.Text.RegularExpressions.Regex.IsMatch(e.Text, @"^\d+$");
        }

        // Логика добавления товара в заказ
        private async void BtnAddProduct_Click(object sender, RoutedEventArgs e)
        {
            if (CmbProduct.SelectedItem is not Product product)
            {
                MessageBox.Show("Выберите товар", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(TxtQuantity.Text, out int quantity) || quantity <= 0)
            {
                MessageBox.Show("Укажите корректное количество", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (CmbBranch.SelectedItem is not Branch selectedBranch)
            {
                MessageBox.Show("Выберите филиал", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var stock = await _context.ProductStocks.FirstOrDefaultAsync(ps => ps.ProductId == product.Id && ps.BranchId == selectedBranch.Id);

            int availableQuantity = stock?.Quantity ?? 0;

            var existingInCart = _items.FirstOrDefault(i => i.ProductId == product.Id);
            int alreadyAdded = existingInCart?.Quantity ?? 0;

            if (quantity + alreadyAdded > availableQuantity)
            {
                MessageBox.Show(
                    $"❌ Недостаточно товара на складе!\n\n" +
                    $"Доступно: {availableQuantity} шт.\n" +
                    $"Уже добавлено в заказ: {alreadyAdded} шт.\n" +
                    $"Можно добавить: {availableQuantity - alreadyAdded} шт.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (existingInCart != null)
            {
                existingInCart.Quantity += quantity;
            }
            else
            {
                _items.Add(new OrderItemViewModel
                {
                    ProductId = product.Id,
                    Product = product,
                    UnitPrice = product.Price,
                    Quantity = quantity
                });
            }

            UpdateTotal();
            TxtQuantity.Text = "1";
        }

        // Удаление товара из заказа
        private void BtnRemoveItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is OrderItemViewModel item)
            {
                _items.Remove(item);
                UpdateTotal();
            }
        }

        // Обновление сууммы 
        private void UpdateTotal()
        {
            decimal total = _items.Sum(i => i.UnitPrice * i.Quantity);
            TxtTotal.Text = $"{total:N2} ₽";
        }

        // Закрытие окна с вохвратом к предыдущей страницу
        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.GoBack();
        }

        // Сохранение данных заказа
        private async void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (CmbUser.SelectedItem is not User user)
                {
                    MessageBox.Show("❌ Выберите клиента из списка", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (CmbBranch.SelectedItem is not Branch branch)
                {
                    MessageBox.Show("❌ Выберите филиал", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var userExists = await _context.Users.AnyAsync(u => u.Id == user.Id);
                if (!userExists)
                {
                    MessageBox.Show($"❌ Пользователь с ID={user.Id} не найден в базе!", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var branchExists = await _context.Branches.AnyAsync(b => b.Id == branch.Id);
                if (!branchExists)
                {
                    MessageBox.Show($"❌ Филиал с ID={branch.Id} не найден в базе!", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (_items.Count == 0)
                {
                    MessageBox.Show("Добавьте хотя бы один товар", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var order = new Order
                {
                    Code = $"ORD-{DateTime.Now:yyyyMMdd-HHmmss}",
                    UserId = user.Id,
                    BranchId = branch.Id,
                    CreatedAt = DateTime.Now,
                    Status = (CmbStatus.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "Processing",
                    TotalAmount = _items.Sum(i => i.UnitPrice * i.Quantity),
                    StorageTime = DateTime.Now.AddDays(7)
                };

                _context.Orders.Add(order);
                await _context.SaveChangesAsync();

                foreach (var item in _items)
                {
                    var productExists = await _context.Products.AnyAsync(p => p.Id == item.ProductId);
                    if (!productExists)
                    {
                        throw new Exception($"Товар с ID={item.ProductId} не найден!");
                    }

                    _context.OrderItems.Add(new OrderItem
                    {
                        OrderId = order.Id,
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice
                    });

                    var stock = await _context.ProductStocks
                        .FirstOrDefaultAsync(ps => ps.ProductId == item.ProductId && ps.BranchId == branch.Id);

                    if (stock != null)
                    {
                        stock.Quantity -= item.Quantity;
                    }
                    else
                    {
                        _context.ProductStocks.Add(new ProductStock
                        {
                            ProductId = item.ProductId,
                            BranchId = branch.Id,
                            Quantity = -item.Quantity
                        });
                    }
                }

                await _context.SaveChangesAsync();

                try
                {
                    _context.AuditLogs.Add(new AuditLog
                    {
                        Timestamp = DateTime.Now,
                        UserId = App.CurrentUserId,
                        Action = "Создание заказа",
                        EntityType = "Order",
                        Description = $"Создан заказ #{order.Code} на сумму {order.TotalAmount:N2} ₽ (клиент: {user.FullName})",
                        IsSuccess = true
                    });
                    await _context.SaveChangesAsync();
                }
                catch (Exception auditEx)
                {
                    System.Diagnostics.Debug.WriteLine($"⚠️ Аудит не записался: {auditEx.Message}");
                }

                MessageBox.Show($"Заказ #{order.Code} успешно создан!", "Успешно",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                NavigationService?.GoBack();
            }
            catch (Exception ex)
            {
                string error = $"❌ Ошибка:\n\n{ex.Message}";
                if (ex.InnerException != null)
                    error += $"\n\nДетали:\n{ex.InnerException.Message}";

                MessageBox.Show(error, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    public class OrderItemViewModel : INotifyPropertyChanged
    {
        private int _quantity;

        public int ProductId { get; set; }
        public Product Product { get; set; }
        public decimal UnitPrice { get; set; }

        public int Quantity
        {
            get { return _quantity; }
            set
            {
                _quantity = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(Total));
            }
        }

        public decimal Total => UnitPrice * Quantity;

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}