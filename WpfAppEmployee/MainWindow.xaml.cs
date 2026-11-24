using Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Models;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using WpfAppEmployee.Pages;
using WpfAppEmployee.Pages.Orders;
using WpfAppEmployee.Pages.Products;
using WpfAppEmployee.Pages.Reports;
using WpfAppEmployee.Pages.Users;

namespace WpfAppEmployee
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly User _currentUser;
        private readonly AppDbContext _context;

        // Инициализация главного окна и его элементов
        public MainWindow(User user)
        {
            InitializeComponent();
            _currentUser = user;
            _context = App.ServiceProvider.GetRequiredService<AppDbContext>();

            TxtUserName.Text = _currentUser.Username;
            TxtUserRole.Text = _currentUser.Role?.Name ?? "User";

            CheckSystemNotifications();

            ApplyPermissions();

            OpenAsTab("Главная", () => new DashboardPage());
            
            //Скрытие подразделов раздела
            SubMenuOrder.Visibility = Visibility.Collapsed;
            SubMenuProducts.Visibility = Visibility.Collapsed;
            SubMenuUsers.Visibility = Visibility.Collapsed;
            SubMenuReports.Visibility = Visibility.Collapsed;

            BtnOrderToggle.IsChecked = false;
            BtnProductsToggle.IsChecked = false;
            BtnUsersToggle.IsChecked = false;
            BtnReportsToggle.IsChecked = false;
        }

        // Проверка и вывод статуса системы или ошибки подключения к БД
        private async void CheckSystemNotifications()
        {
            try
            {
                await Task.Delay(500); // Без задержки не успевает пройти процесс коннекта к БД

                var status = await _context.SystemStatuses.FirstOrDefaultAsync();
                if (status != null && status.IsActive && !string.IsNullOrWhiteSpace(status.EmployeeMessage))
                {
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        var notificationWindow = new SystemNotificationWindow(status.EmployeeMessage, (int)status.Mode);
                        notificationWindow.Owner = this;
                        notificationWindow.ShowDialog();
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"⚠️ Не удалось подключиться к базе данных.\n\nОшибка: {ex.Message}\n\nПроверьте, что файл базы данных существует и не заблокирован.", "Ошибка подключения", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // Отображение определённых разделов для роли
        private void ApplyPermissions()
        {
            BtnDashboard.Visibility = Visibility.Visible;
            var perms = _currentUser.Role?.GetPermissions() ?? new Dictionary<string, bool>();
            bool HasAccess(string section) => !perms.ContainsKey($"{section}_Access") || perms[$"{section}_Access"];

            if (HasAccess("Товары"))
            {
                BtnProductsToggle.Visibility = Visibility.Visible;
                SubMenuProducts.Visibility = Visibility.Visible;
            }
            else
            {
                BtnProductsToggle.Visibility = Visibility.Collapsed;
                SubMenuProducts.Visibility = Visibility.Collapsed;
            }

            if (HasAccess("Заказы"))
            {
                BtnOrderToggle.Visibility = Visibility.Visible;
                SubMenuOrder.Visibility = Visibility.Visible;
            }
            else
            {
                BtnOrderToggle.Visibility = Visibility.Collapsed;
                SubMenuOrder.Visibility = Visibility.Collapsed;
            }

            if (HasAccess("Пользователи"))
            {
                BtnUsersToggle.Visibility = Visibility.Visible;
                SubMenuUsers.Visibility = Visibility.Visible;
            }
            else
            {
                BtnUsersToggle.Visibility = Visibility.Collapsed;
                SubMenuUsers.Visibility = Visibility.Collapsed;
            }

            if (HasAccess("Отчёты"))
            {
                BtnReportsToggle.Visibility = Visibility.Visible;
                SubMenuReports.Visibility = Visibility.Visible;
            }
            else
            {
                BtnReportsToggle.Visibility = Visibility.Collapsed;
                SubMenuReports.Visibility = Visibility.Collapsed;
            }

            BtnVacancies.Visibility = HasAccess("Вакансии") ? Visibility.Visible : Visibility.Collapsed;
            BtnSystemStatus.Visibility = HasAccess("Статус системы") ? Visibility.Visible : Visibility.Collapsed;
            BtnHelp.Visibility = HasAccess("Помощь") ? Visibility.Visible : Visibility.Collapsed;
        }

        // Выход из системы
        private async void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            await AuditLogger.LogAsync(_context, _currentUser.Id, "ВЫХОД_ИЗ_СИСТЕМЫ", "Auth", "Завершение сеанса", true); // Аудит действия
            App.CurrentUserId = null;
            var loginWindow = new LoginWindow(_context);
            loginWindow.Show();
            this.Close();
        }

        // Разворачивание и сворачивание подразделов
        private void BtnUsersToggle_Checked(object sender, RoutedEventArgs e) => SubMenuUsers.Visibility = Visibility.Visible;
        private void BtnUsersToggle_Unchecked(object sender, RoutedEventArgs e) => SubMenuUsers.Visibility = Visibility.Collapsed;

        private void BtnOrderToggle_Checked(object sender, RoutedEventArgs e) => SubMenuOrder.Visibility = Visibility.Visible;
        private void BtnOrderToggle_Unchecked(object sender, RoutedEventArgs e) => SubMenuOrder.Visibility = Visibility.Collapsed;

        private void BtnProductsToggle_Checked(object sender, RoutedEventArgs e) => SubMenuProducts.Visibility = Visibility.Visible;
        private void BtnProductsToggle_Unchecked(object sender, RoutedEventArgs e) => SubMenuProducts.Visibility = Visibility.Collapsed;

        private void BtnReportsToggle_Checked(object sender, RoutedEventArgs e) => SubMenuReports.Visibility = Visibility.Visible;
        private void BtnReportsToggle_Unchecked(object sender, RoutedEventArgs e) => SubMenuReports.Visibility = Visibility.Collapsed;


        // Открытие страниц
        private void BtnDashboard_Click(object sender, RoutedEventArgs e)
            => OpenAsTab("Главная", () => new DashboardPage());

        private void BtnProfile_Click(object sender, RoutedEventArgs e)
        {
            OpenAsTab("Мой профиль", () => new ProfilePage(_currentUser, _context));
        }


        private void BtnHelp_Click(object sender, RoutedEventArgs e)
            => OpenAsTab("Помощь", () => new HelpPage());

        private void BtnVacancies_Click(object sender, RoutedEventArgs e)
            => OpenAsTab("Вакансии", () => new VacanciesPage());

        private void BtnSystemStatus_Click(object sender, RoutedEventArgs e)
            => OpenAsTab("Статус системы", () => new SystemStatusPage(_currentUser));


        private void BtnStaff_Click(object sender, RoutedEventArgs e)
            => OpenAsTab("Сотрудники", () => new StaffPage(_currentUser));

        private void BtnClients_Click(object sender, RoutedEventArgs e)
            => OpenAsTab("Клиенты", () => new ClientsPage());

        private void BtnRoles_Click(object sender, RoutedEventArgs e)
            => OpenAsTab("Роли", () => new RolesPage());

        private void BtnAudit_Click(object sender, RoutedEventArgs e)
            => OpenAsTab("Аудит", () => new AuditLogPage());



        private void BtnIssuanceOrder_Click(object sender, RoutedEventArgs e) 
        {
            var issuanceWindow = new IssuanceOrderWindow(_context);
            issuanceWindow.ShowDialog();
        }

        private void BtnOrderDB_Click(object sender, RoutedEventArgs e)
            => OpenAsTab("База заказов", () => new OrderDBPage());


        private void BtnManageProduct_Click(object sender, RoutedEventArgs e)
            => OpenAsTab("Товары", () => new ProductsPage());

        private void BtnNews_Click(object sender, RoutedEventArgs e)
            => OpenAsTab("Новости", () => new NewsSettingsPage());

        private void BtnReviews_Click(object sender, RoutedEventArgs e)
            => OpenAsTab("Отзывы", () => new ReviewsPage());


        private void BtnSales_Click(object sender, RoutedEventArgs e)
            => OpenAsTab("Отчёт: Продажи", () => new SalesPage());

        private void BtnProductSale_Click(object sender, RoutedEventArgs e)
            => OpenAsTab("Отчёт: Товары", () => new ProductSalePage());

        private void BtnUserSales_Click(object sender, RoutedEventArgs e)
            => OpenAsTab("Отчёт: Клиенты", () => new UserSalePage());

        // Метод открытия страницы
        private void OpenAsTab(string title, Func<Page> pageFactory)
        {
            // Проверка на уже открытую вкладку
            foreach (TabItem tab in MainTabs.Items)
            {
                if (tab.Header.ToString() == title)
                {
                    MainTabs.SelectedItem = tab;
                    return;
                }
            }

            // Само создание вкладки
            Frame frame = new Frame
            {
                NavigationUIVisibility = System.Windows.Navigation.NavigationUIVisibility.Hidden,
                Content = pageFactory()
            };

            TabItem newTab = new TabItem { Header = title, Content = frame };

            // Настройка закрытия после создания вкладки
            newTab.Loaded += (s, e) =>
            {
                if (newTab.Header is string headerText)
                {
                    var stackPanel = FindVisualChild<StackPanel>(newTab);
                    if (stackPanel != null)
                    {
                        var closeBtn = FindVisualChild<Button>(stackPanel);
                        if (closeBtn != null)
                        {
                            closeBtn.Tag = newTab;
                        }
                    }
                }
            };

            // Отображение
            MainTabs.Items.Add(newTab);
            MainTabs.SelectedItem = newTab;
        }

        // Закрытие страницы
        private void CloseTab_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is TabItem tabItem)
            {
                MainTabs.Items.Remove(tabItem);
            }
        }

        // Для внутреннего рекурсивного поиска элемента управления закрытия вкладки (Внутри TabItem)
        private T FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            if (parent == null) return null;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(parent, i);
                if (child is T typedChild) return typedChild;
                T childOfChild = FindVisualChild<T>(child);
                if (childOfChild != null) return childOfChild;
            }
            return null;
        }
    }
}