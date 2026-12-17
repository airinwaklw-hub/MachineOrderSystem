using System.Windows;
using MachineOrderSystem.Shared.Models;

namespace MachineOrderSystem.Client.Views
{
    public partial class OperatorWindow : Window
    {
        private readonly User _currentUser;

        public OperatorWindow(User user)
        {
            InitializeComponent();
            _currentUser = user;
            WelcomeText.Text = $"{user.FirstName} {user.LastName}\n(Оператор)";
        }

        private void BtnOrders_Click(object sender, RoutedEventArgs e) => new OrdersWindow(_currentUser).ShowDialog();

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            new LoginModul().Show();
            Close();
        }

        private void BtnReports_Click(object sender, RoutedEventArgs e)
        {
            new ReportsWindow().ShowDialog();
        }

        private void BtnArchive_Click(object sender, RoutedEventArgs e)
        {
            new ArchiveWindow().ShowDialog();
        }
    }
}