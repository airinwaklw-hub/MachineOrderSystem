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
    public partial class DirectoriesWindow : Window
    {
        private ServerClient _client = new ServerClient();
        private List<Product> _allProducts = new List<Product>();

        public DirectoriesWindow()
        {
            InitializeComponent();
            LoadProducts();
        }

        // Загрузка всех продуктов
        private async void LoadProducts()
        {
            try
            {
                string json = await _client.SendCommandAsync("GET_PRODUCTS");
                _allProducts = JsonConvert.DeserializeObject<List<Product>>(json);
                ProductsGrid.ItemsSource = _allProducts;
            }
            catch (Exception ex) { MessageBox.Show("Ошибка загрузки: " + ex.Message); }
        }

        // Поиск по названию или коду
        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            string search = SearchBox.Text.ToLower();
            if (string.IsNullOrWhiteSpace(search))
                ProductsGrid.ItemsSource = _allProducts;
            else
                ProductsGrid.ItemsSource = _allProducts.Where(p =>
                    (p.Name != null && p.Name.ToLower().Contains(search)) ||
                    (p.Code != null && p.Code.ToLower().Contains(search))).ToList();
        }

        // Добавление
        private async void AddProduct_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NameBox.Text) || string.IsNullOrWhiteSpace(CodeBox.Text) || !decimal.TryParse(PriceBox.Text, out decimal price))
            {
                MessageBox.Show("Заполните корректно название, код и цену!");
                return;
            }

            string currency = (CurrencyCombo.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "руб.";

            decimal? plannedCost = null;
            if (decimal.TryParse(PlannedCostBox.Text, out decimal pc))
                plannedCost = pc;

            var newProduct = new Product
            {
                Name = NameBox.Text,
                Code = CodeBox.Text,
                Unit = "шт",
                NormPrice = price,
                Currency = currency,
                PlannedCost = plannedCost
            };

            try
            {
                await _client.SendCommandAsync("ADD_PRODUCT", newProduct);
                LoadProducts();
                NameBox.Clear(); CodeBox.Clear(); PriceBox.Clear(); PlannedCostBox.Clear();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }

        // Удаление
        private async void DeleteProduct_Click(object sender, RoutedEventArgs e)
        {
            if (ProductsGrid.SelectedItem is not Product selectedProd)
            {
                MessageBox.Show("Выберите продукт для удаления!");
                return;
            }

            if (MessageBox.Show($"Удалить '{selectedProd.Name}'?", "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
            {
                try
                {
                    await _client.SendCommandAsync("DELETE_PRODUCT", selectedProd);
                    LoadProducts();
                }
                catch (Exception ex) { MessageBox.Show("Ошибка удаления: " + ex.Message); }
            }
        }

        // Изменение
        private void EditProduct_Click(object sender, RoutedEventArgs e)
        {
            if (ProductsGrid.SelectedItem is not Product selectedProd)
            {
                MessageBox.Show("Выберите продукт для редактирования!");
                return;
            }

            var editWin = new EditProductWindow(selectedProd);
            editWin.ShowDialog();
            LoadProducts(); // Обновляем таблицу после закрытия
        }

        // Переход к составу
        private void CompositionButton_Click(object sender, RoutedEventArgs e)
        {
            if (ProductsGrid.SelectedItem is not Product selectedProd)
            {
                MessageBox.Show("Выберите продукт, чтобы посмотреть состав!");
                return;
            }

            var catWin = new CatalogWindow(selectedProd);
            catWin.ShowDialog();
        }
    }
}