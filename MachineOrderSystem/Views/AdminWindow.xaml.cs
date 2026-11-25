using System.Windows;
using MachineOrderSystem.Shared.Models;

namespace MachineOrderSystem.Client.Views
{
    public partial class AdminWindow : Window
    {
        private readonly User _currentUser;

        public AdminWindow(User user)
        {
            InitializeComponent();
            _currentUser = user;

            // Выводим имя в боковое меню
            WelcomeText.Text = $"{user.FirstName} {user.LastName}\n(Администратор)";
        }

        private void BtnUsers_Click(object sender, RoutedEventArgs e) => new UsersWindow().ShowDialog();
        private void BtnDirectories_Click(object sender, RoutedEventArgs e) => new DirectoriesWindow().ShowDialog();
        private void BtnProcesses_Click(object sender, RoutedEventArgs e) => new ProcessesWindow().ShowDialog();
        private void BtnMaterials_Click(object sender, RoutedEventArgs e) => new MaterialsWindow().ShowDialog();
            private void BtnSettings_Click(object sender, RoutedEventArgs e) => new SettingsWindow().ShowDialog();

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            new LoginModul().Show();
            Close();
        }
    }
}