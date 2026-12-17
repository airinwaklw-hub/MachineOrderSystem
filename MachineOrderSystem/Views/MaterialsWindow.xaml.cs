using MachineOrderSystem.Client.Services;
using MachineOrderSystem.Client.View;
using MachineOrderSystem.Shared.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace MachineOrderSystem.Client.Views
{
    public partial class MaterialsWindow : Window
    {
        private ServerClient _client = new ServerClient();
        private List<Material> _allMaterials = new List<Material>();
        private readonly bool _canEditPrice;

        public MaterialsWindow(bool canEditPrice = true)
        {
            InitializeComponent();
            _canEditPrice = canEditPrice;
            if (!_canEditPrice)
            {
                // Цену материала устанавливает только экономист
                PriceBox.IsEnabled = false;
                PriceBox.Text = "0";
                PriceBox.ToolTip = "Цену устанавливает экономист";
            }
            LoadData();
        }

        private async void LoadData()
        {
            try
            {
                string json = await _client.SendCommandAsync("GET_MATERIALS");
                _allMaterials = JsonConvert.DeserializeObject<List<Material>>(json);
                MaterialsGrid.ItemsSource = _allMaterials;
            }
            catch (Exception ex) { MessageBox.Show("Ошибка загрузки: " + ex.Message); }
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            string search = SearchBox.Text.ToLower();
            if (string.IsNullOrWhiteSpace(search))
                MaterialsGrid.ItemsSource = _allMaterials;
            else
                MaterialsGrid.ItemsSource = _allMaterials.Where(m => m.Name.ToLower().Contains(search)).ToList();
        }

        private async void AddMaterial_Click(object sender, RoutedEventArgs e)
        {
            decimal price = 0;
            if (string.IsNullOrWhiteSpace(NameBox.Text) ||
                (_canEditPrice && !decimal.TryParse(PriceBox.Text, out price)))
            {
                MessageBox.Show("Заполните корректно название и цену!");
                return;
            }

            string unit = (UnitCombo.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "кг";
            string currency = (CurrencyCombo.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "руб.";

            var mat = new Material { Name = NameBox.Text, Unit = unit, Price = price, Currency = currency };

            try
            {
                await _client.SendCommandAsync("ADD_MATERIAL", mat);
                LoadData();
                NameBox.Clear(); PriceBox.Clear();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }

        private async void DeleteMaterial_Click(object sender, RoutedEventArgs e)
        {
            if (MaterialsGrid.SelectedItem is not Material selectedMat) { MessageBox.Show("Выберите материал!"); return; }
            if (MessageBox.Show($"Удалить '{selectedMat.Name}'?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                try
                {
                    await _client.SendCommandAsync("DELETE_MATERIAL", selectedMat);
                    LoadData();
                }
                catch (Exception ex) { MessageBox.Show("Ошибка удаления: " + ex.Message); }
            }
        }

        private void EditMaterial_Click(object sender, RoutedEventArgs e)
        {
            if (MaterialsGrid.SelectedItem is not Material selectedMat) { MessageBox.Show("Выберите материал!"); return; }
            var editWin = new EditMaterialWindow(selectedMat, _canEditPrice);
            editWin.ShowDialog();
            LoadData();
        }
    }
}