using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using MachineOrderSystem.Client.Services;
using MachineOrderSystem.Shared.Models;

namespace MachineOrderSystem.Client.Views
{
    public partial class EditProductWindow : Window
    {
        private ServerClient _client = new ServerClient();
        private Product _product;
        private readonly bool _canEditPrice;

        public EditProductWindow(Product product, bool canEditPrice = true)
        {
            InitializeComponent();
            _product = product;
            _canEditPrice = canEditPrice;
            if (!_canEditPrice)
            {
                // Денежные поля администратору недоступны: цену и себестоимости устанавливает только экономист
                PriceBox.IsEnabled = false;
                HistoricalCostBox.IsEnabled = false;
                PlannedCostBox.IsEnabled = false;
                CurrencyCombo.IsEnabled = false;
            }

            // Заполняем поля текущими данными
            IdBox.Text = _product.Id.ToString();
            NameBox.Text = _product.Name;
            CodeBox.Text = _product.Code;
            PriceBox.Text = _product.NormPrice.ToString();
            HistoricalCostBox.Text = _product.HistoricalCost?.ToString() ?? "0";
            PlannedCostBox.Text = _product.PlannedCost?.ToString() ?? "0";

            // Выбираем валюту в ComboBox
            foreach (ComboBoxItem item in CurrencyCombo.Items)
            {
                if (item.Content.ToString() == _product.Currency)
                {
                    CurrencyCombo.SelectedItem = item;
                    break;
                }
            }
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NameBox.Text))
            {
                MessageBox.Show("Заполните название!");
                return;
            }

            // Обновляем данные
            _product.Name = NameBox.Text;
            _product.Code = CodeBox.Text;

            // Цену и себестоимости может изменять только экономист (у администратора поля заблокированы)
            if (_canEditPrice)
            {
                if (!decimal.TryParse(PriceBox.Text, out decimal price))
                {
                    MessageBox.Show("Заполните корректно цену!");
                    return;
                }
                _product.NormPrice = price;
                _product.Currency = (CurrencyCombo.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "руб.";

                if (decimal.TryParse(HistoricalCostBox.Text, out decimal hist))
                    _product.HistoricalCost = hist;
                else
                    _product.HistoricalCost = null;

                if (decimal.TryParse(PlannedCostBox.Text, out decimal plan))
                    _product.PlannedCost = plan;
                else
                    _product.PlannedCost = null;
            }

            try
            {
                await _client.SendCommandAsync("UPDATE_PRODUCT", _product);
                MessageBox.Show("Продукт успешно обновлен!");
                Close();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }
    }
}