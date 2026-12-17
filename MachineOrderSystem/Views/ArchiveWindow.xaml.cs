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
    /// <summary>
    /// Архив заказов: заказы в статусе "В архиве" (изготовленные и закрытые).
    /// Из общего списка заказов (OrdersWindow) они скрыты.
    /// </summary>
    public partial class ArchiveWindow : Window
    {
        private readonly ServerClient _client = new ServerClient();
        private List<ProductionOrder> _archivedOrders = new List<ProductionOrder>();

        public ArchiveWindow()
        {
            InitializeComponent();
            LoadData();
        }

        private async void LoadData()
        {
            try
            {
                string json = await _client.SendCommandAsync("GET_ORDERS");
                var all = JsonConvert.DeserializeObject<List<ProductionOrder>>(json) ?? new List<ProductionOrder>();
                _archivedOrders = all.Where(o => o.Status == "В архиве").ToList();
                ApplySearch();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка загрузки архива: " + ex.Message); }
        }

        private void ApplySearch()
        {
            string search = SearchBox.Text.ToLower();
            OrdersGrid.ItemsSource = string.IsNullOrWhiteSpace(search)
                ? _archivedOrders
                : _archivedOrders.Where(o =>
                    (o.OrderNumber != null && o.OrderNumber.ToLower().Contains(search)) ||
                    (o.CompanyName != null && o.CompanyName.ToLower().Contains(search))).ToList();
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => ApplySearch();

        private void Refresh_Click(object sender, RoutedEventArgs e) => LoadData();

        private async void Restore_Click(object sender, RoutedEventArgs e)
        {
            if (OrdersGrid.SelectedItem is not ProductionOrder selectedOrder)
            {
                MessageBox.Show("Выберите заказ для возврата из архива!");
                return;
            }

            if (MessageBox.Show($"Вернуть заказ №{selectedOrder.OrderNumber} из архива?\nЗаказ снова появится в общем списке со статусом «Готов».",
                    "Возврат из архива", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            try
            {
                selectedOrder.Status = "Готов";
                await _client.SendCommandAsync("UPDATE_ORDER_STATUS", selectedOrder);
                LoadData();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка возврата из архива: " + ex.Message); }
        }

        private async void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (OrdersGrid.SelectedItem is not ProductionOrder selectedOrder)
            {
                MessageBox.Show("Выберите заказ для удаления!");
                return;
            }

            if (MessageBox.Show($"Удалить заказ №{selectedOrder.OrderNumber} НАВСЕГДА?\nДействие нельзя отменить.",
                    "Удаление из архива", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;

            try
            {
                await _client.SendCommandAsync("DELETE_ORDER", selectedOrder.Id);
                LoadData();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка удаления: " + ex.Message); }
        }
    }
}
