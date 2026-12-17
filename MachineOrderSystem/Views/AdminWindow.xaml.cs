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

        // Администратор управляет справочниками, но цены ему недоступны (canEditPrice: false)
        private void BtnDirectories_Click(object sender, RoutedEventArgs e) => new DirectoriesWindow(canEditPrice: false).ShowDialog();
        private void BtnMaterials_Click(object sender, RoutedEventArgs e) => new MaterialsWindow(canEditPrice: false).ShowDialog();
        private void BtnProcesses_Click(object sender, RoutedEventArgs e) => new ProcessesWindow(canEditPrice: false).ShowDialog();
        private void BtnUsers_Click(object sender, RoutedEventArgs e) => new UsersWindow().ShowDialog();

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            new LoginModul().Show();
            Close();
        }
    }
}