using System;
using System.Windows;
using TransportCompanyApp.Classes;

namespace TransportCompanyApp.Windows
{
    public partial class ChangePasswordWindow : Window
    {
        private readonly bool _isFirstLogin;

        public ChangePasswordWindow(bool isFirstLogin = false)
        {
            InitializeComponent();
            _isFirstLogin = isFirstLogin;

            if (_isFirstLogin)
            {
                InfoTextBlock.Visibility = Visibility.Visible;
                this.Closing += ChangePasswordWindow_Closing;
            }

            CurrentPasswordBox.Focus();
        }

        private void ChangePasswordWindow_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (_isFirstLogin && Helper.CurrentUser.is_first_login == true)
            {
                MessageBoxResult result = MessageBox.Show(
                    "Вы уверены, что хотите отменить смену пароля?\nВы не сможете продолжить работу без смены пароля.",
                    "Транспортная компания - Подтверждение",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.No)
                    e.Cancel = true;
            }
        }

        private void ChangePasswordButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string currentPassword = CurrentPasswordBox.Password;
                string newPassword     = NewPasswordBox.Password;
                string confirmPassword = ConfirmPasswordBox.Password;

                if (!ValidateInput(currentPassword, newPassword, confirmPassword)) return;
                if (!VerifyCurrentPassword(currentPassword)) return;
                if (!ValidatePasswordMatch(newPassword, confirmPassword)) return;
                if (!ValidateNewPasswordDifferent(currentPassword, newPassword)) return;

                ChangePassword(newPassword);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Произошла ошибка при смене пароля:\n{ex.Message}",
                    "Транспортная компания - Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private bool ValidateInput(string currentPassword, string newPassword, string confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(currentPassword) ||
                string.IsNullOrWhiteSpace(newPassword) ||
                string.IsNullOrWhiteSpace(confirmPassword))
            {
                MessageBox.Show(
                    "Пожалуйста, заполните все обязательные поля.",
                    "Транспортная компания - Предупреждение",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return false;
            }
            return true;
        }

        private bool VerifyCurrentPassword(string currentPassword)
        {
            // Прямое сравнение — без хэширования
            if (Helper.CurrentUser.password_hash != currentPassword)
            {
                MessageBox.Show(
                    "Неверный текущий пароль. Пожалуйста, проверьте введенные данные.",
                    "Транспортная компания - Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                CurrentPasswordBox.Clear();
                CurrentPasswordBox.Focus();
                return false;
            }
            return true;
        }

        private bool ValidatePasswordMatch(string newPassword, string confirmPassword)
        {
            if (newPassword != confirmPassword)
            {
                MessageBox.Show(
                    "Новый пароль и подтверждение не совпадают. Пожалуйста, проверьте введенные данные.",
                    "Транспортная компания - Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                NewPasswordBox.Clear();
                ConfirmPasswordBox.Clear();
                NewPasswordBox.Focus();
                return false;
            }
            return true;
        }

        private bool ValidateNewPasswordDifferent(string currentPassword, string newPassword)
        {
            if (currentPassword == newPassword)
            {
                MessageBox.Show(
                    "Новый пароль должен отличаться от текущего.",
                    "Транспортная компания - Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                NewPasswordBox.Clear();
                ConfirmPasswordBox.Clear();
                NewPasswordBox.Focus();
                return false;
            }
            return true;
        }

        private void ChangePassword(string newPassword)
        {
            // Сохраняем пароль как есть — без хэширования
            Helper.CurrentUser.password_hash = newPassword;
            Helper.CurrentUser.is_first_login = false;
            Helper.db.SaveChanges();

            MessageBox.Show(
                "Пароль успешно изменен.",
                "Транспортная компания - Успех",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            this.Closing -= ChangePasswordWindow_Closing;
            this.Close();
        }
    }
}
