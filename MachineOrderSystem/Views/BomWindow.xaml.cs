using System;
using System.Collections.Generic;
using System.Windows;
using Newtonsoft.Json;
using MachineOrderSystem.Client.Services;
using MachineOrderSystem.Shared.Models;

namespace MachineOrderSystem.Client.Views
{
    public partial class BomWindow : Window
    {
        private ServerClient _client = new ServerClient();
        private List<Product> _products;
        private List<Material> _materials;

        public BomWindow()
        {
            InitializeComponent();
            Loaded += (s, e) => LoadInitialData();
        }

        private async void LoadInitialData()
        {
            try
            {
                string jsonProd = await _client.SendCommandAsync("GET_PRODUCTS");
                _products = JsonConvert.DeserializeObject<List<Product>>(jsonProd);
                ProductCombo.ItemsSource = _products;

                string jsonMat = await _client.SendCommandAsync("GET_MATERIALS");
                _materials = JsonConvert.DeserializeObject<List<Material>>(jsonMat);
                MaterialCombo.ItemsSource = _materials;
            }
            catch (Exception ex) { MessageBox.Show("Ошибка загрузки: " + ex.Message); }
        }

        private async void ProductCombo_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (ProductCombo.SelectedItem is Product selectedProd)
            {
                try
                {
                    string json = await _client.SendCommandAsync("GET_PRODUCT_BOM", selectedProd.Id);
                    var bom = JsonConvert.DeserializeObject<List<ProductMaterial>>(json);
                    BomGrid.ItemsSource = bom;
                    CostResultText.Text = "Себестоимость не рассчитана";
                }
                catch (Exception ex) { MessageBox.Show("Ошибка загрузки спецификации: " + ex.Message); }
            }
        }

        private async void AddMaterial_Click(object sender, RoutedEventArgs e)
        {
            if (ProductCombo.SelectedItem == null || MaterialCombo.SelectedItem == null || !decimal.TryParse(QtyBox.Text, out decimal qty))
            {
                MessageBox.Show("Выберите продукт, материал и введите корректное количество!");
                return;
            }

            var selectedProd = (Product)ProductCombo.SelectedItem;
            var selectedMat = (Material)MaterialCombo.SelectedItem;

            var pm = new ProductMaterial
            {
                ProductId = selectedProd.Id,
                MaterialId = selectedMat.Id,
                Quantity = qty
            };

            try
            {
                await _client.SendCommandAsync("ADD_PRODUCT_MATERIAL", pm);
                ProductCombo_SelectionChanged(null, null); // Обновляем таблицу
            }
            catch (Exception ex) { MessageBox.Show("Ошибка добавления: " + ex.Message); }
        }

        private async void Calculate_Click(object sender, RoutedEventArgs e)
        {
            if (ProductCombo.SelectedItem == null)
            {
                MessageBox.Show("Выберите продукт!");
                return;
            }

            var selectedProd = (Product)ProductCombo.SelectedItem;

            try
            {
                // Отправляем запрос на сервер для расчета
                var req = new MachineOrderSystem.DTO.ServerRequest
                {
                    Command = "CALCULATE_COST",
                    Data = JsonConvert.SerializeObject(selectedProd.Id)
                };

                var resp = await _client.SendAsync(req);

                if (resp != null && resp.Success)
                {
                    CostResultText.Text = resp.Message;
                }
                else
                {
                    MessageBox.Show(resp?.Message ?? "Ошибка расчета");
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка расчета: " + ex.Message); }
        }
    }
}