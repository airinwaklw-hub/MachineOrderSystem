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
    public partial class OrdersWindow : Window
    {
        private ServerClient _client = new ServerClient();
        private List<ProductionOrder> _allOrders = new List<ProductionOrder>();
        private readonly User _currentUser;

        public OrdersWindow(User user)
        {
            InitializeComponent();
            _currentUser = user;
            LoadData();
        }

        // Активные заказы: архивные в общем списке не показываем (они доступны в окне «Архив заказов»)
        private List<ProductionOrder> ActiveOrders() =>
            _allOrders.Where(o => o.Status != "В архиве").ToList();

        public OrdersWindow()
        {
        }

        private async void LoadData()
        {
            try
            {
                // Загружаем продукты для выпадающего списка
                var products = JsonConvert.DeserializeObject<List<Product>>(await _client.SendCommandAsync("GET_PRODUCTS"));
                ProductCombo.ItemsSource = products;

                // Загружаем заказы
                string json = await _client.SendCommandAsync("GET_ORDERS");
                _allOrders = JsonConvert.DeserializeObject<List<ProductionOrder>>(json);
                OrdersGrid.ItemsSource = ActiveOrders();

                // Заполняем статусы
                StatusCombo.ItemsSource = new string[]
                {
                    "Обрабатывается", "Оформлен", "Изготавливается", "Готов", "Отменен"
                };

                // Настройка дат по умолчанию
                StartDatePicker.SelectedDate = DateTime.Now;
                EndDatePicker.SelectedDate = DateTime.Now.AddDays(7);
            }
            catch (Exception ex) { MessageBox.Show("Ошибка загрузки: " + ex.Message); }
        }

        private void Refresh_Click(object sender, RoutedEventArgs e) => LoadData();

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            string search = SearchBox.Text.ToLower();
            if (string.IsNullOrWhiteSpace(search))
                OrdersGrid.ItemsSource = ActiveOrders();
            else
                OrdersGrid.ItemsSource = ActiveOrders().Where(o =>
                    (o.OrderNumber != null && o.OrderNumber.ToLower().Contains(search)) ||
                    (o.CompanyName != null && o.CompanyName.ToLower().Contains(search))).ToList();
        }

        private async void CreateOrder_Click(object sender, RoutedEventArgs e)
        {
            if (ProductCombo.SelectedItem == null || string.IsNullOrWhiteSpace(CompanyBox.Text) ||
                !int.TryParse(QtyBox.Text, out int qty) || StartDatePicker.SelectedDate == null || EndDatePicker.SelectedDate == null)
            {
                MessageBox.Show("Заполните все поля (Компания, Продукт, Кол-во, Даты)!");
                return;
            }

            var p = (Product)ProductCombo.SelectedItem;
            string basis = ((ComboBoxItem)BasisCombo.SelectedItem)?.Content.ToString() ?? "Договор";
            int warranty = int.Parse(((ComboBoxItem)WarrantyCombo.SelectedItem)?.Content.ToString() ?? "12");

            // Цена (расчетная) и итоговая
            decimal unitCost = p.NormPrice;
            decimal unitPrice = unitCost * 1.2m;
            decimal totalPrice = unitPrice * qty;

            var newOrder = new ProductionOrder
            {
                CompanyName = CompanyBox.Text,
                ProductId = p.Id,
                Quantity = qty,
                Basis = basis,
                WarrantyMonths = warranty,
                StartDate = StartDatePicker.SelectedDate.Value,
                EndDate = EndDatePicker.SelectedDate.Value,
                NormCost = unitCost,
                UnitPrice = unitPrice,
                TotalPrice = totalPrice,
                Status = "Обрабатывается",
                CreatedByUserId = _currentUser?.Id ?? 1
            };

            try
            {
                await _client.SendCommandAsync("CREATE_ORDER", newOrder);
                LoadData();
                MessageBox.Show("Заявка успешно сформирована!");
            }
            catch (Exception ex) { MessageBox.Show("Ошибка создания: " + ex.Message); }
        }

        private async void UpdateStatus_Click(object sender, RoutedEventArgs e)
        {
            if (OrdersGrid.SelectedItem is not ProductionOrder selectedOrder || StatusCombo.SelectedItem == null)
            {
                MessageBox.Show("Выберите заказ и новый статус!");
                return;
            }

            string newStatus = StatusCombo.SelectedItem.ToString();

            if (newStatus == "Отменен" && selectedOrder.Status != "Обрабатывается")
            {
                MessageBox.Show("Отменить заказ можно ТОЛЬКО в статусе 'Обрабатывается'!", "Отказ");
                return;
            }

            selectedOrder.Status = newStatus;
            await _client.SendCommandAsync("UPDATE_ORDER_STATUS", selectedOrder);
            LoadData();
        }

        private async void DeleteOrder_Click(object sender, RoutedEventArgs e)
        {
            if (OrdersGrid.SelectedItem is not ProductionOrder selectedOrder)
            {
                MessageBox.Show("Выберите заказ для удаления!");
                return;
            }

            if (MessageBox.Show($"Удалить заказ №{selectedOrder.OrderNumber}?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                try
                {
                    await _client.SendCommandAsync("DELETE_ORDER", selectedOrder.Id);
                    LoadData();
                }
                catch (Exception ex) { MessageBox.Show("Ошибка удаления: " + ex.Message); }
            }
        }

        private async void Archive_Click(object sender, RoutedEventArgs e)
        {
            if (OrdersGrid.SelectedItem is not ProductionOrder selectedOrder) return;

            if (selectedOrder.Status != "Готов")
            {
                MessageBox.Show("В архив можно отправлять только заказы в статусе 'Готов'!", "Отказ");
                return;
            }

            if (MessageBox.Show($"Отправить заказ №{selectedOrder.OrderNumber} в архив?\nЗаказ исчезнет из общего списка и будет доступен в окне «Архив заказов».",
                    "Архивация заказа", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            try
            {
                selectedOrder.Status = "В архиве";
                await _client.SendCommandAsync("UPDATE_ORDER_STATUS", selectedOrder);
                LoadData();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка архивации: " + ex.Message); }
        }
    }
}