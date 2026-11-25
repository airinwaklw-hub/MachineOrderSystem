using System;
using System.Collections.Generic;
using System.Linq; // <--- ОБЯЗАТЕЛЬНО ДЛЯ ПОИСКА
using System.Windows;
using System.Windows.Controls;
using Newtonsoft.Json;
using MachineOrderSystem.Client.Services;
using MachineOrderSystem.Shared.Models;

namespace MachineOrderSystem.Client.Views
{
    public partial class UsersWindow : Window
    {
        private ServerClient _client = new ServerClient();
        private List<User> _allUsers = new List<User>();

        public UsersWindow()
        {
            InitializeComponent();
            LoadUsers();
        }

        private async void LoadUsers()
        {
            try
            {
                string json = await _client.SendCommandAsync("GET_USERS");
                _allUsers = JsonConvert.DeserializeObject<List<User>>(json);
                UsersGrid.ItemsSource = _allUsers;
            }
            catch (Exception ex) { MessageBox.Show("Ошибка загрузки: " + ex.Message); }
        }

        // ВОТ ТОТ САМЫЙ МЕТОД, КОТОРОГО НЕ ХВАТАЛО
        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            string search = SearchBox.Text.ToLower();
            if (string.IsNullOrWhiteSpace(search))
                UsersGrid.ItemsSource = _allUsers;
            else
                UsersGrid.ItemsSource = _allUsers.Where(u =>
                    (u.FirstName != null && u.FirstName.ToLower().Contains(search)) ||
                    (u.LastName != null && u.LastName.ToLower().Contains(search)) ||
                    (u.Login != null && u.Login.ToLower().Contains(search))).ToList();
        }

        private void EditUser_Click(object sender, RoutedEventArgs e)
        {
            if (UsersGrid.SelectedItem is not User selectedUser) { MessageBox.Show("Выберите пользователя!"); return; }
            var editWin = new EditUserWindow(selectedUser);
            editWin.ShowDialog();
            LoadUsers();
        }

        private async void DeleteUser_Click(object sender, RoutedEventArgs e)
        {
            if (UsersGrid.SelectedItem is not User selectedUser) { MessageBox.Show("Выберите пользователя!"); return; }
            if (MessageBox.Show($"Удалить пользователя '{selectedUser.Login}'?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                try
                {
                    await _client.SendCommandAsync("DELETE_USER", selectedUser);
                    LoadUsers();
                }
                catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
            }
        }

        private void AddUser_Click(object sender, RoutedEventArgs e)
        {
            // Если у вас есть окно добавления пользователя
        }
    }
}