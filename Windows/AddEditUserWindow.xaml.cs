using System;
using System.Linq;
using System.Windows;
using TransportCompanyApp.Classes;
using TransportCompanyApp.Model;

namespace TransportCompanyApp.Windows
{
    public partial class AddEditUserWindow : Window
    {
        private readonly AppUser _editingUser;   // null = режим добавления
        private readonly bool _isEditMode;

        // ── Добавление ─────────────────────────────────────────────────────────
        public AddEditUserWindow()
        {
            InitializeComponent();
            _isEditMode = false;
            TitleTextBlock.Text = "Добавление пользователя";
            PasswordLabel.Text = "Пароль *";
            LoadComboBoxes();
        }

        // ── Редактирование ─────────────────────────────────────────────────────
        public AddEditUserWindow(AppUser user)
        {
            InitializeComponent();
            _isEditMode = true;
            _editingUser = user;
            TitleTextBlock.Text = "Редактирование пользователя";
            PasswordLabel.Text = "Пароль (оставьте пустым, чтобы не менять)";
            LoadComboBoxes();
            FillFields(user);
        }

        // ── Загрузка выпадающих списков ────────────────────────────────────────

        private void LoadComboBoxes()
        {
            try
            {
                var employees = Helper.db.Employee.OrderBy(e => e.full_name).ToList();
                EmployeeCombo.ItemsSource = employees;

                var roles = Helper.db.User_Role.OrderBy(r => r.role_id).ToList();
                RoleCombo.ItemsSource = roles;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных:\n{ex.Message}",
                    "Транспортная компания - Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // ── Заполнение полей при редактировании ────────────────────────────────

        private void FillFields(AppUser user)
        {
            UserIdTextBox.Text = user.user_id.ToString();
            // При редактировании ID нельзя менять (первичный ключ) —
            // раскомментируйте строку ниже, если хотите запретить:
            // UserIdTextBox.IsReadOnly = true;

            LoginTextBox.Text = user.login;
            PasswordTextBox.Text = "";  // пароль не показываем

            EmployeeCombo.SelectedItem = EmployeeCombo.Items
                .Cast<Employee>()
                .FirstOrDefault(e => e.employee_id == user.employee_id);

            RoleCombo.SelectedItem = RoleCombo.Items
                .Cast<User_Role>()
                .FirstOrDefault(r => r.role_id == user.role_id);
        }

        // ── Сохранение ─────────────────────────────────────────────────────────

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Валидация
                if (!int.TryParse(UserIdTextBox.Text.Trim(), out int newId) || newId <= 0)
                {
                    MessageBox.Show("ID должен быть положительным целым числом.",
                        "Транспортная компания - Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                string login = LoginTextBox.Text.Trim();
                string password = PasswordTextBox.Text.Trim();

                if (string.IsNullOrWhiteSpace(login))
                {
                    MessageBox.Show("Введите логин.",
                        "Транспортная компания - Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!_isEditMode && string.IsNullOrWhiteSpace(password))
                {
                    MessageBox.Show("Введите пароль.",
                        "Транспортная компания - Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (EmployeeCombo.SelectedItem == null)
                {
                    MessageBox.Show("Выберите сотрудника.",
                        "Транспортная компания - Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (RoleCombo.SelectedItem == null)
                {
                    MessageBox.Show("Выберите роль.",
                        "Транспортная компания - Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var selectedEmployee = (Employee)EmployeeCombo.SelectedItem;
                var selectedRole = (User_Role)RoleCombo.SelectedItem;

                if (_isEditMode)
                    UpdateUser(newId, login, password, selectedEmployee, selectedRole);
                else
                    CreateUser(newId, login, password, selectedEmployee, selectedRole);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении:\n{ex.Message}",
                    "Транспортная компания - Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CreateUser(int id, string login, string password,
                                 Employee employee, User_Role role)
        {
            // Проверка: логин уже занят
            if (Helper.db.AppUser.Any(u => u.login.ToLower() == login.ToLower()))
            {
                MessageBox.Show("Пользователь с таким логином уже существует.",
                    "Транспортная компания - Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Проверка: ID уже занят
            if (Helper.db.AppUser.Any(u => u.user_id == id))
            {
                MessageBox.Show($"Пользователь с ID {id} уже существует.",
                    "Транспортная компания - Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var newUser = new AppUser
            {
                user_id = id,
                login = login,
                password_hash = password,   // пароль хранится как есть (без хэширования)
                employee_id = employee.employee_id,
                role_id = role.role_id,
                is_blocked = false,
                failed_attempts = 0,
                is_first_login = true,
                last_login_date = null
            };

            Helper.db.AppUser.Add(newUser);
            Helper.db.SaveChanges();

            MessageBox.Show("Пользователь успешно добавлен.",
                "Транспортная компания - Успех", MessageBoxButton.OK, MessageBoxImage.Information);

            DialogResult = true;
            Close();
        }

        private void UpdateUser(int newId, string login, string password,
                                 Employee employee, User_Role role)
        {
            var user = Helper.db.AppUser.Find(_editingUser.user_id);
            if (user == null)
            {
                MessageBox.Show("Пользователь не найден в базе данных.",
                    "Транспортная компания - Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Проверка: логин занят другим пользователем
            if (Helper.db.AppUser.Any(u => u.login.ToLower() == login.ToLower()
                                           && u.user_id != _editingUser.user_id))
            {
                MessageBox.Show("Пользователь с таким логином уже существует.",
                    "Транспортная компания - Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Если ID изменился — проверяем, что новый ID не занят
            if (newId != _editingUser.user_id)
            {
                if (Helper.db.AppUser.Any(u => u.user_id == newId))
                {
                    MessageBox.Show($"Пользователь с ID {newId} уже существует.",
                        "Транспортная компания - Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // EF не умеет менять PK напрямую — удаляем и создаём заново
                var copy = new AppUser
                {
                    user_id = newId,
                    login = login,
                    password_hash = string.IsNullOrWhiteSpace(password) ? user.password_hash : password,
                    employee_id = employee.employee_id,
                    role_id = role.role_id,
                    is_blocked = user.is_blocked,
                    failed_attempts = user.failed_attempts,
                    is_first_login = user.is_first_login,
                    last_login_date = user.last_login_date
                };

                Helper.db.AppUser.Remove(user);
                Helper.db.SaveChanges();
                Helper.db.AppUser.Add(copy);
                Helper.db.SaveChanges();
            }
            else
            {
                user.login = login;
                user.employee_id = employee.employee_id;
                user.role_id = role.role_id;

                if (!string.IsNullOrWhiteSpace(password))
                    user.password_hash = password;

                Helper.db.SaveChanges();
            }

            MessageBox.Show("Данные пользователя успешно обновлены.",
                "Транспортная компания - Успех", MessageBoxButton.OK, MessageBoxImage.Information);

            DialogResult = true;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
