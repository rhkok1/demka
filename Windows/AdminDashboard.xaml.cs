using System;
using System.Linq;
using System.Windows;
using TransportCompanyApp.Classes;
using TransportCompanyApp.Model;

namespace TransportCompanyApp.Windows
{
    public partial class AdminDashboard : Window
    {
        public AdminDashboard()
        {
            InitializeComponent();
            LoadUserInfo();
            LoadUsersData();
        }

        private void LoadUserInfo()
        {
            if (Helper.CurrentUser != null && Helper.CurrentUser.Employee != null)
            {
                UserInfoTextBlock.Text = $"Пользователь: {Helper.CurrentUser.Employee.full_name} ({Helper.CurrentUser.login})";
            }
        }

        private void LoadUsersData()
        {
            try
            {
                Helper.RefreshContext();

                var users = Helper.db.AppUser
                    .Include("Employee")
                    .Include("User_Role")
                    .OrderBy(u => u.user_id)
                    .ToList();

                UsersDataGrid.ItemsSource = users;
                StatusTextBlock.Text = $"Загружено пользователей: {users.Count}";
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Ошибка загрузки данных:\n{ex.Message}",
                    "Транспортная компания - Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void AddUserButton_Click(object sender, RoutedEventArgs e)
        {
            AddEditUserWindow addWindow = new AddEditUserWindow();

            if (addWindow.ShowDialog() == true)
            {
                LoadUsersData();
            }
        }

        private void EditUserButton_Click(object sender, RoutedEventArgs e)
        {
            AppUser selectedUser = UsersDataGrid.SelectedItem as AppUser;

            if (selectedUser == null)
            {
                MessageBox.Show(
                    "Пожалуйста, выберите пользователя для редактирования.",
                    "Транспортная компания - Предупреждение",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            AddEditUserWindow editWindow = new AddEditUserWindow(selectedUser);

            if (editWindow.ShowDialog() == true)
            {
                LoadUsersData();
            }
        }

        private void UnblockUserButton_Click(object sender, RoutedEventArgs e)
        {
            AppUser selectedUser = UsersDataGrid.SelectedItem as AppUser;

            if (selectedUser == null)
            {
                MessageBox.Show(
                    "Пожалуйста, выберите пользователя для разблокировки.",
                    "Транспортная компания - Предупреждение",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            if (selectedUser.is_blocked != true)
            {
                MessageBox.Show(
                    "Выбранный пользователь не заблокирован.",
                    "Транспортная компания - Информация",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            MessageBoxResult result = MessageBox.Show(
                $"Вы уверены, что хотите разблокировать пользователя \"{selectedUser.login}\"?",
                "Транспортная компания - Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    var userToUnblock = Helper.db.AppUser.Find(selectedUser.user_id);

                    if (userToUnblock != null)
                    {
                        userToUnblock.is_blocked = false;
                        userToUnblock.failed_attempts = 0;
                        Helper.db.SaveChanges();

                        MessageBox.Show(
                            "Пользователь успешно разблокирован.",
                            "Транспортная компания - Успех",
                            MessageBoxButton.OK,
                            MessageBoxImage.Information);

                        LoadUsersData();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        $"Ошибка при разблокировке пользователя:\n{ex.Message}",
                        "Транспортная компания - Ошибка",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                }
            }
        }

        private void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            LoadUsersData();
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