using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using TransportCompanyApp.Classes;
using TransportCompanyApp.Model;

namespace TransportCompanyApp.Windows
{
    public partial class LoginWindow : Window
    {
        // ── Капча ──────────────────────────────────────────────────────────────
        private const int Cols = 2;
        private const int Rows = 2;
        private const int PieceW = 120;
        private const int PieceH = 80;
        private const int ThumbW = 55;
        private const int ThumbH = 36;

        private static readonly Color[] PaletteColors =
        {
            Color.FromRgb(33, 150, 243),
            Color.FromRgb(76, 175, 80),
            Color.FromRgb(255, 152, 0),
            Color.FromRgb(244, 67, 54),
        };

        private class PuzzlePiece
        {
            public int Index;
            public int CorrectCol;
            public int CorrectRow;
            public Color Fill;
            public string Label;
            public int PlacedCol = -1;
            public int PlacedRow = -1;
        }

        private List<PuzzlePiece> _pieces = new List<PuzzlePiece>();
        private PuzzlePiece _dragging;
        private bool _captchaPassed;

        public LoginWindow()
        {
            InitializeComponent();
            LoginTextBox.Focus();
            BuildCaptcha();
        }

        // ══════════════════════════════════════════════════════════════════════
        //  КАПЧА
        // ══════════════════════════════════════════════════════════════════════

        private void BuildCaptcha()
        {
            _captchaPassed = false;
            CaptchaStatusText.Text = "";
            CaptchaStatusText.Foreground = Brushes.Gray;

            _pieces.Clear();
            var rnd = new Random();
            var indices = Enumerable.Range(0, Cols * Rows).OrderBy(_ => rnd.Next()).ToList();

            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Cols; c++)
                {
                    int idx = r * Cols + c;
                    _pieces.Add(new PuzzlePiece
                    {
                        Index = idx,
                        CorrectCol = c,
                        CorrectRow = r,
                        Fill = PaletteColors[idx % PaletteColors.Length],
                        Label = ((char)('A' + idx)).ToString()
                    });
                }

            DrawSource();

            PiecesPanel.Items.Clear();
            foreach (int i in indices)
                PiecesPanel.Items.Add(CreateThumbBorder(_pieces[i]));

            AssemblyCanvas.Children.Clear();
            DrawGridHints();
        }

        private void DrawSource()
        {
            SourceCanvas.Children.Clear();
            double sw = SourceCanvas.Width / Cols;
            double sh = SourceCanvas.Height / Rows;

            foreach (var p in _pieces)
            {
                var rect = new Rectangle
                {
                    Width = sw - 1, Height = sh - 1,
                    Fill = new SolidColorBrush(p.Fill),
                    Stroke = Brushes.White, StrokeThickness = 1
                };
                Canvas.SetLeft(rect, p.CorrectCol * sw);
                Canvas.SetTop(rect, p.CorrectRow * sh);
                SourceCanvas.Children.Add(rect);

                var tb = new TextBlock
                {
                    Text = p.Label, FontSize = 14, FontWeight = FontWeights.Bold,
                    Foreground = Brushes.White, IsHitTestVisible = false
                };
                Canvas.SetLeft(tb, p.CorrectCol * sw + sw / 2 - 6);
                Canvas.SetTop(tb, p.CorrectRow * sh + sh / 2 - 9);
                SourceCanvas.Children.Add(tb);
            }
        }

        private Border CreateThumbBorder(PuzzlePiece piece)
        {
            var inner = new Grid { Width = ThumbW, Height = ThumbH };
            inner.Children.Add(new Rectangle { Fill = new SolidColorBrush(piece.Fill), Width = ThumbW, Height = ThumbH });
            inner.Children.Add(new TextBlock
            {
                Text = piece.Label, FontSize = 13, FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            });

            var border = new Border
            {
                Child = inner, BorderBrush = Brushes.White,
                BorderThickness = new Thickness(2), Margin = new Thickness(4),
                Cursor = Cursors.Hand, Tag = piece
            };
            border.MouseMove += Piece_MouseMove;
            return border;
        }

        private void DrawGridHints()
        {
            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Cols; c++)
                {
                    var rect = new Rectangle
                    {
                        Width = PieceW, Height = PieceH,
                        Stroke = new SolidColorBrush(Color.FromRgb(144, 202, 249)),
                        StrokeThickness = 1.5,
                        StrokeDashArray = new DoubleCollection { 4, 3 },
                        Fill = Brushes.Transparent, IsHitTestVisible = false
                    };
                    Canvas.SetLeft(rect, c * PieceW);
                    Canvas.SetTop(rect, r * PieceH);
                    AssemblyCanvas.Children.Add(rect);
                }
        }

        private void Piece_MouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton != MouseButtonState.Pressed) return;
            var border = sender as Border;
            if (border == null) return;
            _dragging = border.Tag as PuzzlePiece;
            if (_dragging == null) return;
            DragDrop.DoDragDrop(border, _dragging, DragDropEffects.Move);
        }

        private void AssemblyCanvas_DragOver(object sender, DragEventArgs e)
        {
            e.Effects = DragDropEffects.Move;
            e.Handled = true;
        }

        private void AssemblyCanvas_Drop(object sender, DragEventArgs e)
        {
            if (_dragging == null) return;

            Point pos = e.GetPosition(AssemblyCanvas);
            int col = Math.Max(0, Math.Min(Cols - 1, (int)(pos.X / PieceW)));
            int row = Math.Max(0, Math.Min(Rows - 1, (int)(pos.Y / PieceH)));

            var existing = _pieces.FirstOrDefault(p => p.PlacedCol == col && p.PlacedRow == row);
            if (existing != null)
            {
                existing.PlacedCol = _dragging.PlacedCol;
                existing.PlacedRow = _dragging.PlacedRow;
            }

            _dragging.PlacedCol = col;
            _dragging.PlacedRow = row;
            _dragging = null;

            RedrawAssembly();
            CheckCaptcha();
        }

        private void RedrawAssembly()
        {
            AssemblyCanvas.Children.Clear();
            DrawGridHints();

            foreach (var p in _pieces)
            {
                if (p.PlacedCol < 0) continue;

                var rect = new Rectangle
                {
                    Width = PieceW - 2, Height = PieceH - 2,
                    Fill = new SolidColorBrush(p.Fill), IsHitTestVisible = false
                };
                Canvas.SetLeft(rect, p.PlacedCol * PieceW + 1);
                Canvas.SetTop(rect, p.PlacedRow * PieceH + 1);
                AssemblyCanvas.Children.Add(rect);

                var tb = new TextBlock
                {
                    Text = p.Label, FontSize = 20, FontWeight = FontWeights.Bold,
                    Foreground = Brushes.White, IsHitTestVisible = false
                };
                Canvas.SetLeft(tb, p.PlacedCol * PieceW + PieceW / 2 - 8);
                Canvas.SetTop(tb, p.PlacedRow * PieceH + PieceH / 2 - 14);
                AssemblyCanvas.Children.Add(tb);
            }
        }

        private void CheckCaptcha()
        {
            bool allPlaced = _pieces.All(p => p.PlacedCol >= 0);
            if (!allPlaced)
            {
                CaptchaStatusText.Text = "Перетащите все фрагменты";
                CaptchaStatusText.Foreground = Brushes.Gray;
                _captchaPassed = false;
                return;
            }

            bool correct = _pieces.All(p => p.PlacedCol == p.CorrectCol && p.PlacedRow == p.CorrectRow);
            _captchaPassed = correct;
            CaptchaStatusText.Text = correct ? "✔ Капча пройдена" : "✘ Расположение неверно, попробуйте ещё раз";
            CaptchaStatusText.Foreground = correct
                ? new SolidColorBrush(Color.FromRgb(56, 142, 60))
                : new SolidColorBrush(Color.FromRgb(211, 47, 47));
        }

        private void RefreshCaptcha_Click(object sender, RoutedEventArgs e) => BuildCaptcha();

        // ══════════════════════════════════════════════════════════════════════
        //  АВТОРИЗАЦИЯ
        // ══════════════════════════════════════════════════════════════════════

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string login = LoginTextBox.Text.Trim();
                string password = PasswordBox.Password;

                if (!ValidateInput(login, password)) return;

                if (!_captchaPassed)
                {
                    MessageBox.Show(
                        "Пожалуйста, правильно соберите изображение (капча).",
                        "Транспортная компания - Капча",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                AppUser user = FindUser(login);

                if (user == null) { ShowLoginError(); BuildCaptcha(); return; }
                if (IsUserBlocked(user)) return;

                // Проверка пароля: прямое сравнение (без хэширования)
                if (user.password_hash != password)
                {
                    HandleFailedLogin(user);
                    BuildCaptcha();
                    return;
                }

                HandleSuccessfulLogin(user);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Произошла ошибка при авторизации:\n{ex.Message}",
                    "Транспортная компания - Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool ValidateInput(string login, string password)
        {
            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show(
                    "Пожалуйста, заполните все обязательные поля (Логин и Пароль).",
                    "Транспортная компания - Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            return true;
        }

        private AppUser FindUser(string login)
            => Helper.db.AppUser.FirstOrDefault(u => u.login.ToLower() == login.ToLower());

        private bool IsUserBlocked(AppUser user)
        {
            if (user.is_blocked == true)
            {
                MessageBox.Show("Вы заблокированы. Обратитесь к администратору.",
                    "Транспортная компания - Блокировка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return true;
            }

            if (user.last_login_date.HasValue &&
                (DateTime.Now - user.last_login_date.Value).TotalDays > Helper.InactivityDaysLimit)
            {
                user.is_blocked = true;
                Helper.db.SaveChanges();
                MessageBox.Show("Вы заблокированы. Обратитесь к администратору.",
                    "Транспортная компания - Блокировка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return true;
            }

            return false;
        }

        private void HandleFailedLogin(AppUser user)
        {
            user.failed_attempts = (user.failed_attempts ?? 0) + 1;

            if (user.failed_attempts >= Helper.MaxFailedAttempts)
            {
                user.is_blocked = true;
                Helper.db.SaveChanges();
                MessageBox.Show("Вы заблокированы. Обратитесь к администратору.",
                    "Транспортная компания - Блокировка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            else
            {
                Helper.db.SaveChanges();
                ShowLoginError();
            }

            PasswordBox.Clear();
        }

        private void HandleSuccessfulLogin(AppUser user)
        {
            user.failed_attempts = 0;
            user.last_login_date = DateTime.Now;
            Helper.CurrentUser = user;

            bool isFirstLogin = user.is_first_login == true;

            if (isFirstLogin)
            {
                Helper.db.SaveChanges();
                new ChangePasswordWindow(isFirstLogin: true).ShowDialog();

                if (Helper.CurrentUser.is_first_login == true)
                {
                    MessageBox.Show("Для продолжения работы необходимо сменить пароль.",
                        "Транспортная компания - Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
            }
            else
            {
                Helper.db.SaveChanges();
                MessageBox.Show("Вы успешно авторизовались.",
                    "Транспортная компания - Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }

            OpenDashboard(user);
        }

        private void OpenDashboard(AppUser user)
        {
            Window dashboard = user.role_id == 1 ? (Window)new AdminDashboard() : new UserDashboard();
            dashboard.Show();
            this.Close();
        }

        private void ShowLoginError()
        {
            MessageBox.Show(
                "Вы ввели неверный логин или пароль. Пожалуйста проверьте ещё раз введенные данные",
                "Транспортная компания - Ошибка авторизации",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
