using System;
using System.Windows;
using MachineOrderSystem.Client.Services;
using MachineOrderSystem.Shared.Models;

namespace MachineOrderSystem.Client.View // <-- Должно совпадать с XAML!
{
    public partial class EditProcessWindow : Window
    {
        private ServerClient _client = new ServerClient();
        private ProductionProcess _process;
        private readonly bool _canEditPrice;

        public EditProcessWindow(ProductionProcess process, bool canEditPrice = true)
        {
            InitializeComponent();
            _process = process;
            _canEditPrice = canEditPrice;
            if (!_canEditPrice)
            {
                // Администратор видит стоимость часа, но изменить её может только экономист
                CostBox.IsEnabled = false;
                CostBox.ToolTip = "Стоимость часа устанавливает экономист";
            }
            NameBox.Text = _process.Name;
            DeptBox.Text = _process.Department;
            TimeBox.Text = _process.StandardTime.ToString();
            CostBox.Text = _process.CostPerHour.ToString();
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            decimal cost = (decimal)_process.CostPerHour;
            if (string.IsNullOrWhiteSpace(NameBox.Text) || !decimal.TryParse(TimeBox.Text, out decimal time) ||
                (_canEditPrice && !decimal.TryParse(CostBox.Text, out cost)))
            {
                MessageBox.Show("Введите корректные данные!");
                return;
            }

            _process.Name = NameBox.Text;
            _process.Department = DeptBox.Text;
            _process.StandardTime = time;
            _process.CostPerHour = cost;

            try
            {
                await _client.SendCommandAsync("UPDATE_PROCESS", _process);
                MessageBox.Show("Процесс обновлен!");
                Close();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }
    }
}