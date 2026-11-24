using Data;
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
using System.Windows.Shapes;
using Microsoft.EntityFrameworkCore;

namespace WpfAppEmployee.Pages.Orders
{
    /// <summary>
    /// Логика взаимодействия для IssuanceOrderWindow.xaml
    /// </summary>
    public partial class IssuanceOrderWindow : Window
    {
        private readonly AppDbContext _context;

        public IssuanceOrderWindow(AppDbContext context)
        {
            InitializeComponent();
            _context = context;
        }

        // Закрытие окна
        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        // Метод-выдачи заказа
        private async void BtnIssue_Click(object sender, RoutedEventArgs e)
        {
            string code = TxtCode.Text.Trim();
            if (string.IsNullOrEmpty(code))
            {
                MessageBox.Show("Введите код заказа!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var order = await _context.Orders
                .Include(o => o.User)
                .FirstOrDefaultAsync(o => o.Code == code);

            if (order == null)
            {
                MessageBox.Show("❌ Заказ с таким кодом не найден", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (order.Status == "Completed")
            {
                MessageBox.Show("⚠️ Этот заказ уже выдан!", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var res = MessageBox.Show($"Выдать заказ {order.Code} клиенту {order.User.FullName}?\nСумма: {order.TotalAmount:N2} ₽",
                "Подтверждение выдачи", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (res == MessageBoxResult.Yes)
            {
                order.Status = "Completed"; // Изменение статуса заказа в завершённый

                await _context.SaveChangesAsync();

                MessageBox.Show("Заказ успешно выдан!", "Успешно", MessageBoxButton.OK, MessageBoxImage.Information);
                this.Close();
            }
        }
    }
}
