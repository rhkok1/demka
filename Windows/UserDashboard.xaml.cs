using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using TransportCompanyApp.Classes;
using TransportCompanyApp.Model;

namespace TransportCompanyApp.Windows
{
    public partial class UserDashboard : Window
    {
        private List<Vehicle> _allVehicles = new List<Vehicle>();

        public UserDashboard()
        {
            InitializeComponent();
            LoadUserInfo();
            LoadVehicles();
        }

        private void LoadUserInfo()
        {
            if (Helper.CurrentUser != null && Helper.CurrentUser.Employee != null)
            {
                UserInfoTextBlock.Text =
                    $"Пользователь: {Helper.CurrentUser.Employee.full_name} ({Helper.CurrentUser.login})";
            }
        }

        // ── Загрузка транспортных средств ──────────────────────────────────────

        private void LoadVehicles()
        {
            try
            {
                Helper.RefreshContext();

                _allVehicles = Helper.db.Vehicle
                    .Include("Vehicle_Status")
                    .OrderBy(v => v.vehicle_id)
                    .ToList();

                // Заполнить комбобокс статусов (первый элемент — «Все»)
                var statuses = _allVehicles
                    .Where(v => v.Vehicle_Status != null)
                    .Select(v => v.Vehicle_Status.status_name)
                    .Distinct()
                    .OrderBy(s => s)
                    .ToList();

                StatusFilterCombo.SelectionChanged -= StatusFilter_Changed;
                StatusFilterCombo.Items.Clear();
                StatusFilterCombo.Items.Add("Все");
                foreach (var s in statuses)
                    StatusFilterCombo.Items.Add(s);
                StatusFilterCombo.SelectedIndex = 0;
                StatusFilterCombo.SelectionChanged += StatusFilter_Changed;

                ApplyFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Ошибка загрузки транспортных средств:\n{ex.Message}",
                    "Транспортная компания - Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void ApplyFilter()
        {
            string search = SearchBox.Text?.Trim().ToLower() ?? "";
            string statusFilter = StatusFilterCombo.SelectedItem as string;

            var filtered = _allVehicles.AsEnumerable();

            if (!string.IsNullOrEmpty(search))
            {
                filtered = filtered.Where(v =>
                    (v.license_plate != null && v.license_plate.ToLower().Contains(search)) ||
                    (v.model != null && v.model.ToLower().Contains(search)));
            }

            if (!string.IsNullOrEmpty(statusFilter) && statusFilter != "Все")
            {
                filtered = filtered.Where(v =>
                    v.Vehicle_Status != null &&
                    v.Vehicle_Status.status_name == statusFilter);
            }

            var result = filtered.ToList();
            VehiclesDataGrid.ItemsSource = result;
            StatusTextBlock.Text = $"Показано: {result.Count} из {_allVehicles.Count} транспортных средств";
        }

        // ── Обработчики событий ────────────────────────────────────────────────

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilter();
        }

        private void StatusFilter_Changed(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilter();
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            SearchBox.Text = "";
            LoadVehicles();
        }

        private void ChangePasswordButton_Click(object sender, RoutedEventArgs e)
        {
            ChangePasswordWindow changePasswordWindow = new ChangePasswordWindow(isFirstLogin: false);
            changePasswordWindow.ShowDialog();
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBoxResult result = MessageBox.Show(
                "Вы уверены, что хотите выйти из системы?",
                "Транспортная компания - Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                Helper.CurrentUser = null;
                LoginWindow loginWindow = new LoginWindow();
                loginWindow.Show();
                this.Close();
            }
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (Helper.CurrentUser != null)
            {
                MessageBoxResult result = MessageBox.Show(
                    "Вы уверены, что хотите закрыть приложение?",
                    "Транспортная компания - Подтверждение",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.No)
                {
                    e.Cancel = true;
                }
                else
                {
                    Application.Current.Shutdown();
                }
            }
        }
    }
}
