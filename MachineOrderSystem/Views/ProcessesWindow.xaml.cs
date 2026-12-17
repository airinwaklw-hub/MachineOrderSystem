using MachineOrderSystem.Client.Services;
using MachineOrderSystem.Client.View;
using MachineOrderSystem.Shared.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Windows;

namespace MachineOrderSystem.Client.Views // Обязательно с буквой S
{
    public partial class ProcessesWindow : Window
    {
        private ServerClient _client = new ServerClient();
        private readonly bool _canEditPrice;

        public ProcessesWindow(bool canEditPrice = true)
        {
            InitializeComponent();
            _canEditPrice = canEditPrice;
            if (!_canEditPrice)
            {
                // Стоимость часа устанавливает только экономист
                CostBox.IsEnabled = false;
                CostBox.Text = "0";
                CostBox.ToolTip = "Стоимость часа устанавливает экономист";
            }
            Loaded += (s, e) => LoadData();
        }

        private async void LoadData()
        {
            try
            {
                string json = await _client.SendCommandAsync("GET_PROCESSES");
                var procs = JsonConvert.DeserializeObject<List<ProductionProcess>>(json);
                ProcessesGrid.ItemsSource = procs;
            }
            catch (Exception ex) { MessageBox.Show("Ошибка загрузки: " + ex.Message); }
        }

        private void Refresh_Click(object sender, RoutedEventArgs e) => LoadData();

        private async void AddProcess_Click(object sender, RoutedEventArgs e)
        {
            decimal cost = 0;
            if (string.IsNullOrWhiteSpace(NameBox.Text) ||
                !decimal.TryParse(TimeBox.Text, out decimal time) ||
                (_canEditPrice && !decimal.TryParse(CostBox.Text, out cost)))
            {
                MessageBox.Show("Заполните все поля корректно (время и стоимость — числа)!");
                return;
            }

            var proc = new ProductionProcess
            {
                Name = NameBox.Text,
                Department = DeptBox.Text,
                StandardTime = time,
                CostPerHour = cost
            };

            try
            {
                await _client.SendCommandAsync("ADD_PROCESS", proc);
                NameBox.Clear();
                DeptBox.Clear();
                LoadData();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка добавления: " + ex.Message); }
        }

        private void EditProcess_Click(object sender, RoutedEventArgs e)
        {
            if (ProcessesGrid.SelectedItem is not ProductionProcess selectedProc)
            {
                MessageBox.Show("Выберите процесс из таблицы!");
                return;
            }

            var editWin = new EditProcessWindow(selectedProc, _canEditPrice);
            editWin.ShowDialog();
            LoadData(); // Обновляем таблицу после закрытия окна
        }

        private async void DeleteProcess_Click(object sender, RoutedEventArgs e)
        {
            if (ProcessesGrid.SelectedItem is not ProductionProcess selectedProc)
            {
                MessageBox.Show("Выберите процесс из таблицы!");
                return;
            }

            if (MessageBox.Show($"Удалить процесс '{selectedProc.Name}'?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                try
                {
                    await _client.SendCommandAsync("DELETE_PROCESS", selectedProc);
                    LoadData();
                }
                catch (Exception ex) { MessageBox.Show("Ошибка удаления: " + ex.Message); }
            }
        }
    }
}