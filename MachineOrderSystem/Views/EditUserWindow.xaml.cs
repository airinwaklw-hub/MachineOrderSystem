using System;
using System.Windows;
using MachineOrderSystem.Client.Services;
using MachineOrderSystem.Server.Services;
using MachineOrderSystem.Shared.Models;

namespace MachineOrderSystem.Client.Views
{
    public partial class EditUserWindow : Window
    {
        private ServerClient _client = new ServerClient();
        private User _user;
        private readonly bool _isAdminTarget;

        public EditUserWindow(User user)
        {
            InitializeComponent();
            _user = user;
            _isAdminTarget = user.Role == UserRole.Admin;
            if (_isAdminTarget)
            {
                // Логин и пароль администратора изменять запрещено
                LoginBox.IsReadOnly = true;
                LoginBox.Background = System.Windows.Media.Brushes.LightGray;
                NewPasswordBox.IsEnabled = false;
                AdminWarning.Visibility = Visibility.Visible;
            }
            LoginBox.Text = _user.Login;
            FirstNameBox.Text = _user.FirstName;
            LastNameBox.Text = _user.LastName;
            RoleBox.Text = ((int)_user.Role).ToString();
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(RoleBox.Text, out int roleInt))
            {
                if (!_isAdminTarget)
                {
                    if (string.IsNullOrWhiteSpace(LoginBox.Text))
                    {
                        MessageBox.Show("Логин не может быть пустым!");
                        return;
                    }
                    _user.Login = LoginBox.Text.Trim();

                    // Новый пароль задан — храним только его MD5-хэш, как при входе
                    if (!string.IsNullOrWhiteSpace(NewPasswordBox.Password))
                        _user.PasswordHash = AuthService.Md5(NewPasswordBox.Password);
                }

                _user.FirstName = FirstNameBox.Text;
                _user.LastName = LastNameBox.Text;
                _user.Role = (UserRole)roleInt;

                try
                {
                    await _client.SendCommandAsync("UPDATE_USER", _user);
                    MessageBox.Show("Пользователь обновлен!");
                    Close();
                }
                catch (Exception ex) { MessageBox.Show(ex.Message); }
            }
            else MessageBox.Show("Некорректная роль!");
        }
    }
}