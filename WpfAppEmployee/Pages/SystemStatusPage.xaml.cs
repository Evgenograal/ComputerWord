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

namespace WpfAppEmployee.Pages
{
    /// <summary>
    /// Логика взаимодействия для SystemStatusPage.xaml
    /// </summary>
    public partial class SystemStatusPage : Page
    {
        private readonly AppDbContext _context;
        private readonly User _currentUser;
        private SystemStatus _currentStatus;

        public SystemStatusPage(User currentUser)
        {
            InitializeComponent();
            _context = App.ServiceProvider.GetRequiredService<AppDbContext>();
            _currentUser = currentUser;
            LoadCurrentStatus();
        }

        // Загрузка данных активного режима статуса системы
        private async void LoadCurrentStatus()
        {
            _currentStatus = await _context.SystemStatuses.FirstOrDefaultAsync() ?? new SystemStatus();

            switch (_currentStatus.Mode)
            {
                case SystemMode.Normal:
                    RbNormal.IsChecked = true;
                    break;
                case SystemMode.Inventory:
                    RbInventory.IsChecked = true;
                    break;
                case SystemMode.Maintenance:
                    RbMaintenance.IsChecked = true;
                    break;
            }

            TxtEmployeeMessage.Text = _currentStatus.EmployeeMessage;
            TxtClientMessage.Text = _currentStatus.ClientMessage ?? "";

            UpdateModeBadge((int)_currentStatus.Mode);
            TxtLastUpdate.Text = $"Обновлено: {_currentStatus.UpdatedAt:dd.MM.yyyy HH:mm}";
        }

        // Метод-обработчик переключения режимов статуса
        private void Mode_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (RbNormal.IsChecked == true)
            {
                TxtEmployeeMessage.Text = "Система работает в штатном режиме";
                TxtClientMessage.Text = "";
            }
            else if (RbInventory.IsChecked == true)
            {
                TxtEmployeeMessage.Text = "⚠️ ВНИМАНИЕ: Система в режиме инвентаризации.";
                TxtClientMessage.Text = "Уважаемые покупатели! На сайте проводится инвентаризация. Оформление заказов временно недоступно. Приносим извинения за неудобства.";
            }
            else if (RbMaintenance.IsChecked == true)
            {
                TxtEmployeeMessage.Text = "🔧 ТЕХОБСЛУЖИВАНИЕ: Доступ только для сотрудников.";
                TxtClientMessage.Text = "На сайте проводятся технические работы. Пожалуйста, попробуйте позже.";
            }
        }

        // Применение изменения статуса системы
        private async void BtnApplyMode_Click(object sender, RoutedEventArgs e)
        {
            int newMode = RbNormal.IsChecked == true ? 0 :
                         RbInventory.IsChecked == true ? 1 : 2;

            string employeeMsg = TxtEmployeeMessage.Text.Trim();
            string clientMsg = TxtClientMessage.Text.Trim();

            if (string.IsNullOrWhiteSpace(employeeMsg))
            {
                MessageBox.Show("Введите сообщение для сотрудников", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                if (_currentStatus.Id == 0)
                {
                    _currentStatus = new SystemStatus
                    {
                        Mode = (SystemMode)newMode,
                        EmployeeMessage = employeeMsg,
                        ClientMessage = clientMsg,
                        UpdatedAt = DateTime.Now,
                        UpdatedByUserId = _currentUser.Id,
                        IsActive = true
                    };
                    _context.SystemStatuses.Add(_currentStatus);
                }
                else
                {
                    _currentStatus.Mode = (SystemMode)newMode;
                    _currentStatus.EmployeeMessage = employeeMsg;
                    _currentStatus.ClientMessage = clientMsg;
                    _currentStatus.UpdatedAt = DateTime.Now;
                    _currentStatus.UpdatedByUserId = _currentUser.Id;
                }

                await _context.SaveChangesAsync();

                string modeName = newMode == 0 ? "ШТАТНЫЙ" : newMode == 1 ? "ИНВЕНТАРИЗАЦИЯ" : "ТЕХОБСЛУЖИВАНИЕ";
                
                await AuditLogger.LogAsync(_context, _currentUser.Id, "СМЕНА_РЕЖИМА_СИСТЕМЫ", "System",
                    $"Режим изменён на: {modeName}. Сообщение: {employeeMsg}", true); // ЗАпись в журнал аудита

                MessageBox.Show($"Режим системы изменён на: {modeName}", "Успешно",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                UpdateModeBadge(newMode);
                TxtLastUpdate.Text = $"Обновлено: {DateTime.Now:dd.MM.yyyy HH:mm}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Ошибка: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);

                await AuditLogger.LogAsync(_context, _currentUser.Id, "ОШИБКА_СМЕНЫ_РЕЖИМА", "System",
                    $"Не удалось изменить режим: {ex.Message}", false);
            }
        }

        // Визуальное обновление интерфейса под статус
        private void UpdateModeBadge(int mode)
        {
            string text = mode == 0 ? "Штатный режим" : mode == 1 ? "Инвентаризация" : "Техобслуживание";
            string color = mode == 0 ? "#27AE60" : mode == 1 ? "#E67E22" : "#E74C3C";

            TxtCurrentMode.Text = text;
            CurrentModeBadge.Background = new System.Windows.Media.SolidColorBrush(
                (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(color));
        }
    }
}
