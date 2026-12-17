using System.Windows;
using MachineOrderSystem.Shared.Models;

namespace MachineOrderSystem.Client.Views
{
    public partial class EconomistWindow : Window
    {
        private readonly User _currentUser;

        public EconomistWindow(User user)
        {
            InitializeComponent();
            _currentUser = user;
            WelcomeText.Text = $"{user.FirstName} {user.LastName}\n(Экономист)";
        }

        private void BtnCatalog_Click(object sender, RoutedEventArgs e) => new CatalogWindow().ShowDialog();
        private void BtnMaterials_Click(object sender, RoutedEventArgs e) => new MaterialsWindow(canEditPrice: true).ShowDialog();
        private void BtnProcesses_Click(object sender, RoutedEventArgs e) => new ProcessesWindow(canEditPrice: true).ShowDialog();
        private void BtnAnalysis_Click(object sender, RoutedEventArgs e) => new CostAnalysisWindow().ShowDialog();
        private void BtnSettings_Click(object sender, RoutedEventArgs e) => new SettingsWindow().ShowDialog();

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            new LoginModul().Show();
            Close();
        }
    }
}