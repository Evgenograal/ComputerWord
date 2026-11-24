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

namespace WpfAppEmployee.Pages
{
    /// <summary>
    /// Логика взаимодействия для SystemNotificationWindow.xaml
    /// </summary>
    public partial class SystemNotificationWindow : Window
    {
        // Метод для отображения сообщения уведомления об активном статусе системы
        public SystemNotificationWindow(string message, int mode)
        {
            InitializeComponent();
            TxtMessage.Text = message;
            string color = mode == 1 ? "#E67E22" : "#E74C3C";
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
