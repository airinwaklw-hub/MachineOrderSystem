using System;
using System.Windows;
using MachineOrderSystem.Client.Services;
using MachineOrderSystem.Shared.Models;

namespace MachineOrderSystem.Client.Views
{
    public partial class EditUserWindow : Window
    {
        private ServerClient _client = new ServerClient();
        private User _user;

        public EditUserWindow(User user)
        {
            InitializeComponent();
            _user = user;
            LoginBox.Text = _user.Login;
            FirstNameBox.Text = _user.FirstName;
            LastNameBox.Text = _user.LastName;
            RoleBox.Text = ((int)_user.Role).ToString();
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(RoleBox.Text, out int roleInt))
            {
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