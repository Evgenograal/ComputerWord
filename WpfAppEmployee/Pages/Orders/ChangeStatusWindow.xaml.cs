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
using System.Windows.Shapes;

namespace WpfAppEmployee.Pages.Orders
{
    /// <summary>
    /// Логика взаимодействия для ChangeStatusWindow.xaml
    /// </summary>
    public partial class ChangeStatusWindow : Window
    {
        public string SelectedStatus { get; private set; }

        public ChangeStatusWindow(Order order)
        {
            InitializeComponent();
            SetCurrentStatus(order.Status);
        }

        // Статусы заказа
        private void SetCurrentStatus(string status)
        {
            switch (status)
            {
                case "Processing":
                    RbProcessing.IsChecked = true;
                    break;
                case "Ready":
                    RbReady.IsChecked = true;
                    break;
                case "Shipped":
                    RbShipped.IsChecked = true;
                    break;
                case "Completed":
                    RbCompleted.IsChecked = true;
                    break;
                case "Cancelled":
                    RbCancelled.IsChecked = true;
                    break;
            }
        }

        // Закрытие окна
        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        // Сохранение изменений - изменения статуса заказа
        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (RbProcessing.IsChecked == true)
                SelectedStatus = "Processing";
            else if (RbReady.IsChecked == true)
                SelectedStatus = "Ready";
            else if (RbShipped.IsChecked == true)
                SelectedStatus = "Shipped";
            else if (RbCompleted.IsChecked == true)
                SelectedStatus = "Completed";
            else if (RbCancelled.IsChecked == true)
                SelectedStatus = "Cancelled";

            DialogResult = true;
            Close();
        }
    }
}
