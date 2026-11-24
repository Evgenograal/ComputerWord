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

namespace WpfAppEmployee.Pages.Users
{
    /// <summary>
    /// Логика взаимодействия для RolesPage.xaml
    /// </summary>
    public partial class RolesPage : Page
    {
        private readonly AppDbContext _context;
        private Role _selectedRole;

        // Словарь для разделов при настройки прав
        private readonly Dictionary<string, string[]> _permissionSchema = new()
        {
            ["Товары"] = new[] { "Access" },
            ["Заказы"] = new[] { "Access" },
            ["Пользователи"] = new[] { "Access" },
            ["Отчёты"] = new[] { "Access" },
            ["Статус системы"] = new[] { "Access" },
            ["Вакансии"] = new[] { "Access" },
            ["Помощь"] = new[] { "Access" }
        };

        public RolesPage()
        {
            InitializeComponent();
            _context = App.ServiceProvider.GetRequiredService<AppDbContext>();
            LoadRoles();
        }

        // Загрузка всех ролей из базы
        private async void LoadRoles()
        {
            var roles = await _context.Roles
                .Include(r => r.Users)
                .ToListAsync();
            dgRoles.ItemsSource = roles;
        }

        // Метод-обработчик выбора (роли)
        private void dgRoles_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _selectedRole = dgRoles.SelectedItem as Role;
            if (_selectedRole == null) return;

            TxtRoleName.Text = $"Настройка прав: {_selectedRole.Name}";
            BuildPermissionUI();
        }

        // Генерация и сбор интерфейса прав доступа
        private void BuildPermissionUI()
        {
            PanelPermissions.Children.Clear();
            var perms = _selectedRole.GetPermissions();

            foreach (var section in _permissionSchema)
            {
                var group = new GroupBox
                {
                    Header = section.Key,
                    Foreground = System.Windows.Media.Brushes.Gray,
                    Margin = new Thickness(0, 0, 0, 10)
                };

                var stack = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(10) };

                string key = $"{section.Key}_Access";
                var chk = new CheckBox
                {
                    Content = "Доступ к разделу",
                    Margin = new Thickness(0, 0, 15, 0),
                    Tag = key,
                    IsChecked = !perms.ContainsKey(key) || perms[key]
                };
                stack.Children.Add(chk);

                group.Content = stack;
                PanelPermissions.Children.Add(group);
            }
        }

        // Сохранение и применение прав доступа
        private async void BtnSavePermissions_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedRole == null) return;

            var newPerms = new Dictionary<string, bool>();
            foreach (CheckBox chk in PanelPermissions.Children.OfType<GroupBox>()
                .SelectMany(g => (g.Content as StackPanel).Children.OfType<CheckBox>()))
            {
                newPerms[(string)chk.Tag] = chk.IsChecked == true;
            }

            _selectedRole.SetPermissions(newPerms);
            await _context.SaveChangesAsync();

            MessageBox.Show("Права сохранены!", "Успешно", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        // Создание новой роли
        private async void BtnAddRole_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.SaveFileDialog(); 
            var name = Microsoft.VisualBasic.Interaction.InputBox("Введите название новой роли:", "Новая роль", "Менеджер");  // ввод данных через окно ввнода VB
            if (string.IsNullOrWhiteSpace(name)) return;

            if (await _context.Roles.AnyAsync(r => r.Name == name))
            {
                MessageBox.Show("Роль с таким названием уже существует", "Ошибка");
                return;
            }

            var role = new Role { Name = name, PermissionsJson = "{}" };
            _context.Roles.Add(role);
            await _context.SaveChangesAsync();
            LoadRoles();
        }

        // Удаление выбранной роли
        private async void BtnDeleteRole_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedRole == null) return;
            if (_selectedRole.Users?.Any() == true)
            {
                MessageBox.Show("Нельзя удалить роль, у которой есть пользователи", "Ошибка");
                return;
            }

            var res = MessageBox.Show($"Удалить роль '{_selectedRole.Name}'?", "Подтверждение", MessageBoxButton.YesNo);
            if (res == MessageBoxResult.Yes)
            {
                _context.Roles.Remove(_selectedRole);
                await _context.SaveChangesAsync();
                LoadRoles();
            }
        }
    }
}
