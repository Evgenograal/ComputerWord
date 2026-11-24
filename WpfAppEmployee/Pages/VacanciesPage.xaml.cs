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
    /// Логика взаимодействия для VacanciesPage.xaml
    /// </summary>
    public partial class VacanciesPage : Page
    {
        private readonly AppDbContext _context;
        private List<Vacancy> _vacancies = new();
        private int _currentIndex = 0;

        public VacanciesPage()
        {
            InitializeComponent();
            _context = App.ServiceProvider.GetRequiredService<AppDbContext>();
            LoadVacancies();
        }

        // Загрузка данных вакансии
        private async Task LoadVacancies()
        {
            _vacancies = await _context.Vacancies
                .OrderByDescending(v => v.CreatedAt)
                .ToListAsync();

            if (_vacancies.Count > 0)
            {
                _currentIndex = 0;
                ShowCurrentVacancy();
            }
            else
            {
                ClearForm();
            }
        }

        // Заполнение полей формы
        private void ShowCurrentVacancy()
        {
            if (_currentIndex >= 0 && _currentIndex < _vacancies.Count)
            {
                var vacancy = _vacancies[_currentIndex];
                TxtTitle.Text = vacancy.Title;
                TxtDescription.Text = vacancy.Description;
                TxtRequirements.Text = vacancy.Requirements;
                ChkIsActive.IsChecked = vacancy.IsActive;
            }
        }

        // Очистка формы при добавлении новой вакансии
        private void ClearForm()
        {
            TxtTitle.Text = "";
            TxtDescription.Text = "";
            TxtRequirements.Text = "";
            ChkIsActive.IsChecked = true;
            _currentIndex = -1;
        }

        // Метожы основных кнопок управления
        // Метод сохранения изменений
        private async void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtTitle.Text))
            {
                MessageBox.Show("Введите название вакансии", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                TxtTitle.Focus();
                return;
            }

            try
            {
                if (_currentIndex == -1 || _currentIndex >= _vacancies.Count)
                {
                    var newVacancy = new Vacancy
                    {
                        Title = TxtTitle.Text.Trim(),
                        Description = TxtDescription.Text.Trim(),
                        Requirements = TxtRequirements.Text.Trim(),
                        IsActive = ChkIsActive.IsChecked ?? true,
                        CreatedAt = DateTime.Now
                    };

                    _context.Vacancies.Add(newVacancy);
                    await _context.SaveChangesAsync();

                    await LoadVacancies();

                    _currentIndex = _vacancies.Count - 1;

                    MessageBox.Show("Вакансия создана", "Успешно",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    var vacancy = _vacancies[_currentIndex];
                    vacancy.Title = TxtTitle.Text.Trim();
                    vacancy.Description = TxtDescription.Text.Trim();
                    vacancy.Requirements = TxtRequirements.Text.Trim();
                    vacancy.IsActive = ChkIsActive.IsChecked ?? true;

                    _context.Vacancies.Update(vacancy);
                    await _context.SaveChangesAsync();

                    _vacancies[_currentIndex] = vacancy;

                    MessageBox.Show("Вакансия обновлена", "Успешно",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Ошибка: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Удаление вакансии
        private async void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (_currentIndex < 0 || _currentIndex >= _vacancies.Count)
            {
                MessageBox.Show("Нет вакансии для удаления", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show("Удалить эту вакансию?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    var vacancy = _vacancies[_currentIndex];
                    _context.Vacancies.Remove(vacancy);
                    await _context.SaveChangesAsync();

                    _vacancies.RemoveAt(_currentIndex);

                    if (_vacancies.Count > 0)
                    {
                        _currentIndex = Math.Max(0, _currentIndex - 1);
                        ShowCurrentVacancy();
                    }
                    else
                    {
                        ClearForm();
                    }

                    MessageBox.Show("Вакансия удалена", "Успешно",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"❌ Ошибка: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // Перелистывание вперёд
        private void BtnPrevious_Click(object sender, RoutedEventArgs e)
        {
            if (_currentIndex > 0)
            {
                _currentIndex--;
                ShowCurrentVacancy();
            }
        }

        // Перелистывание назад
        private void BtnNext_Click(object sender, RoutedEventArgs e)
        {
            if (_currentIndex < _vacancies.Count - 1)
            {
                _currentIndex++;
                ShowCurrentVacancy();
            }
        }

        // Метод создания новой вакансии
        private void BtnNew_Click(object sender, RoutedEventArgs e)
        {
            ClearForm();
            TxtTitle.Focus();
        }
    }
}
