using System;
using System.Windows;
using Newtonsoft.Json;
using MachineOrderSystem.Client.Services;
using MachineOrderSystem.Shared.Models;

namespace MachineOrderSystem.Client.Views
{
    public partial class SettingsWindow : Window
    {
        private ServerClient _client = new ServerClient();

        public SettingsWindow()
        {
            InitializeComponent();
            Loaded += (s, e) => LoadSettings();
        }

        private async void LoadSettings()
        {
            try
            {
                string json = await _client.SendCommandAsync("GET_SETTINGS");
                var set = JsonConvert.DeserializeObject<CompanySettings>(json);
                if (set != null)
                {
                    OverheadBox.Text = set.OverheadPercent.ToString();
                    AdminBox.Text = set.AdminPercent.ToString();
                    CommBox.Text = set.CommercialPercent.ToString();
                    RentBox.Text = set.RentCost.ToString();
                    UtilityBox.Text = set.UtilityCost.ToString();
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var set = new CompanySettings
                {
                    OverheadPercent = decimal.Parse(OverheadBox.Text),
                    AdminPercent = decimal.Parse(AdminBox.Text),
                    CommercialPercent = decimal.Parse(CommBox.Text),
                    RentCost = decimal.Parse(RentBox.Text),
                    UtilityCost = decimal.Parse(UtilityBox.Text)
                };

                await _client.SendCommandAsync("UPDATE_SETTINGS", set);
                MessageBox.Show("Настройки сохранены!");
                Close();
            }
            catch { MessageBox.Show("Проверьте правильность введенных чисел!"); }
        }
    }
}