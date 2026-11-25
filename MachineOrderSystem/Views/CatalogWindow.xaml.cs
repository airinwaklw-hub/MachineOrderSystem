using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Newtonsoft.Json;
using MachineOrderSystem.Client.Services;
using MachineOrderSystem.Shared.Models;

namespace MachineOrderSystem.Client.Views
{
    public partial class CatalogWindow : Window
    {
        private ServerClient _client = new ServerClient();
        private Product _initialProduct;

        public CatalogWindow(Product product = null)
        {
            InitializeComponent();
            _initialProduct = product;
            LoadInitialData();
        }

        private async void LoadInitialData()
        {
            try
            {
                var products = JsonConvert.DeserializeObject<List<Product>>(await _client.SendCommandAsync("GET_PRODUCTS"));
                ProductCombo.ItemsSource = products;

                MaterialCombo.ItemsSource = JsonConvert.DeserializeObject<List<Material>>(await _client.SendCommandAsync("GET_MATERIALS"));
                ProcessCombo.ItemsSource = JsonConvert.DeserializeObject<List<ProductionProcess>>(await _client.SendCommandAsync("GET_PROCESSES"));

                if (_initialProduct != null)
                {
                    ProductCombo.SelectedItem = products.FirstOrDefault(p => p.Id == _initialProduct.Id);
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка загрузки: " + ex.Message); }
        }

        private async void ProductCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ProductCombo.SelectedItem is Product selectedProd)
            {
                try
                {
                    var bom = JsonConvert.DeserializeObject<List<ProductMaterial>>(await _client.SendCommandAsync("GET_PRODUCT_BOM", selectedProd.Id));
                    BomGrid.ItemsSource = bom;

                    var procs = JsonConvert.DeserializeObject<List<ProductProcess>>(await _client.SendCommandAsync("GET_PRODUCT_PROCESSES", selectedProd.Id));
                    ProcessGrid.ItemsSource = procs;
                }
                catch (Exception ex) { MessageBox.Show("Ошибка загрузки состава: " + ex.Message); }
            }
        }

        private async void AddMaterial_Click(object sender, RoutedEventArgs e)
        {
            if (ProductCombo.SelectedItem == null || MaterialCombo.SelectedItem == null || !decimal.TryParse(MatQtyBox.Text, out decimal qty))
            {
                MessageBox.Show("Выберите продукт, материал и введите количество!");
                return;
            }

            var pm = new ProductMaterial
            {
                ProductId = ((Product)ProductCombo.SelectedItem).Id,
                MaterialId = ((Material)MaterialCombo.SelectedItem).Id,
                Quantity = qty
            };

            await _client.SendCommandAsync("ADD_PRODUCT_MATERIAL", pm);
            ProductCombo_SelectionChanged(null, null); // Обновляем таблицу
        }

        private async void DeleteMaterial_Click(object sender, RoutedEventArgs e)
        {
            if (BomGrid.SelectedItem is not ProductMaterial selectedMat)
            {
                MessageBox.Show("Выберите материал в таблице!");
                return;
            }

            try
            {
                await _client.SendCommandAsync("DELETE_PRODUCT_MATERIAL", selectedMat);
                ProductCombo_SelectionChanged(null, null);
            }
            catch (Exception ex) { MessageBox.Show("Ошибка удаления: " + ex.Message); }
        }

        private async void AddProcess_Click(object sender, RoutedEventArgs e)
        {
            if (ProductCombo.SelectedItem == null || ProcessCombo.SelectedItem == null)
            {
                MessageBox.Show("Выберите продукт и процесс!");
                return;
            }

            var pp = new ProductProcess
            {
                ProductId = ((Product)ProductCombo.SelectedItem).Id,
                ProcessId = ((ProductionProcess)ProcessCombo.SelectedItem).Id
            };

            await _client.SendCommandAsync("ADD_PRODUCT_PROCESS", pp);
            ProductCombo_SelectionChanged(null, null);
        }

        private async void DeleteProcess_Click(object sender, RoutedEventArgs e)
        {
            if (ProcessGrid.SelectedItem is not ProductProcess selectedProc)
            {
                MessageBox.Show("Выберите процесс в таблице!");
                return;
            }

            try
            {
                await _client.SendCommandAsync("DELETE_PRODUCT_PROCESS", selectedProc);
                ProductCombo_SelectionChanged(null, null);
            }
            catch (Exception ex) { MessageBox.Show("Ошибка удаления: " + ex.Message); }
        }

        // Обновление количества прямо в таблице
        private async void BomGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            if (e.EditAction == DataGridEditAction.Cancel) return;

            if (e.Row.Item is ProductMaterial editedMaterial)
            {
                var textBox = e.EditingElement as TextBox;
                if (textBox != null && decimal.TryParse(textBox.Text, out decimal newQty))
                {
                    if (newQty <= 0)
                    {
                        MessageBox.Show("Количество должно быть больше нуля!");
                        return;
                    }

                    editedMaterial.Quantity = newQty;
                    try
                    {
                        await _client.SendCommandAsync("UPDATE_PRODUCT_MATERIAL", editedMaterial);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Ошибка обновления: " + ex.Message);
                    }
                }
            }
        }

        private async void Calculate_Click(object sender, RoutedEventArgs e)
        {
            if (ProductCombo.SelectedItem == null)
            {
                MessageBox.Show("Выберите изделие!");
                return;
            }

            var selectedProd = (Product)ProductCombo.SelectedItem;

            try
            {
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
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
        }
    }
}