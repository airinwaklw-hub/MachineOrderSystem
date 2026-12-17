using System;
using System.Windows;
using Newtonsoft.Json;
using MachineOrderSystem.Server.Services; // Подключаем твой AuthService
using MachineOrderSystem.Shared.Models;
using MachineOrderSystem.DTO;

namespace MachineOrderSystem.Client.Views
{
    public partial class LoginModul : Window
    {
        public LoginModul()
        {
            InitializeComponent();
        }

        // Показать / скрыть пароль (кнопка с глазом👁)
        private void ShowPassword_Click(object sender, RoutedEventArgs e)
        {
            if (VisiblePasswordBox.Visibility == Visibility.Visible)
            {
                PasswordBox.Password = VisiblePasswordBox.Text;
                VisiblePasswordBox.Visibility = Visibility.Collapsed;
                PasswordBox.Visibility = Visibility.Visible;
                ShowPasswordButton.Content = "👁";
            }
            else
            {
                VisiblePasswordBox.Text = PasswordBox.Password;
                PasswordBox.Visibility = Visibility.Collapsed;
                VisiblePasswordBox.Visibility = Visibility.Visible;
                ShowPasswordButton.Content = "🙈";
            }
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Создаем сервис напрямую
                var authService = new AuthService();

                // Формируем запрос
                // Если пароль «подглядывают», текст берём из открытого поля
                string password = VisiblePasswordBox.Visibility == Visibility.Visible
                    ? VisiblePasswordBox.Text
                    : PasswordBox.Password;

                var req = new LoginRequest
                {
                    Login = LoginTextBox.Text,
                    Password = password
                };

                // Вызываем метод напрямую (без TCP-сокетов и портов)
                var resp = authService.Login(req);

                if (resp != null && resp.Success)
                {
                    var user = JsonConvert.DeserializeObject<User>(resp.Data);

                    // Открываем нужное окно в зависимости от роли
                    if (user.Role == UserRole.Admin)
                        new AdminWindow(user).Show();
                    else if (user.Role == UserRole.Economist)
                        new EconomistWindow(user).Show();
                    else
                        new OperatorWindow(user).Show();

                    this.Close();
                }
                else
                {
                    ErrorText.Text = resp?.Message ?? "Неверный логин или пароль";
                }
            }
            catch (Exception ex)
            {
                ErrorText.Text = "Ошибка входа: " + ex.Message;
            }
        }
    }
}