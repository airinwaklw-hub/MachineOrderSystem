using System;
using System.Collections.Generic;
using System.IO;
using System.Linq; // <--- Обязательно для поиска
using System.Windows;
using System.Windows.Controls;
using Newtonsoft.Json;
using MachineOrderSystem.Client.Services;
using MachineOrderSystem.Shared.Models;
using Xceed.Document.NET;
using Xceed.Words.NET;

namespace MachineOrderSystem.Client.Views
{
    public partial class ReportsWindow : Window
    {
        private ServerClient _client = new ServerClient();
        private List<ProductionOrder> _allOrders = new List<ProductionOrder>();

        public ReportsWindow()
        {
            InitializeComponent();
            DateText.Text = $"Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm}";
            LoadData();
        }

        private async void LoadData()
        {
            try
            {
                string json = await _client.SendCommandAsync("GET_ORDERS");
                var orders = JsonConvert.DeserializeObject<List<ProductionOrder>>(json)
                             ?? new List<ProductionOrder>();

                // В отчётах архивные заказы не показываем
                _allOrders = orders.Where(o => o.Status != "В архиве").ToList();

                OrdersGrid.ItemsSource = _allOrders;
                UpdateExportButtonState();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка загрузки: " + ex.Message); }
        }

        private void Refresh_Click(object sender, RoutedEventArgs e) => LoadData();

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            string search = SearchBox.Text.ToLower();
            if (string.IsNullOrWhiteSpace(search))
                OrdersGrid.ItemsSource = _allOrders;
            else
                OrdersGrid.ItemsSource = _allOrders.Where(o =>
                    (o.OrderNumber != null && o.OrderNumber.ToLower().Contains(search)) ||
                    (o.CompanyName != null && o.CompanyName.ToLower().Contains(search))).ToList();
        }

        // Экспорт в Word доступен только при выборе ровно ОДНОГО заказа
        private void OrdersGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateExportButtonState();
        }

        private void UpdateExportButtonState()
        {
            // Кнопку ищем по имени во время выполнения, а не по сгенерированному полю —
            // так код не зависит от перегенерации ReportsWindow.g.cs в Visual Studio
            if (FindName("ExportWordButton") is not Button exportButton) return;

            bool exactlyOneSelected = OrdersGrid.SelectedItems.Count == 1
                                      && OrdersGrid.SelectedItem is ProductionOrder;
            exportButton.IsEnabled = exactlyOneSelected;
            exportButton.ToolTip = exactlyOneSelected
                ? "Сформировать отчёт Word по выбранному заказу"
                : "Сначала выберите один заказ в таблице";
        }

        private async void ExportWord_Click(object sender, RoutedEventArgs e)
        {
            // Отчёт формируется только по одному выбранному заказу
            if (OrdersGrid.SelectedItems.Count != 1 ||
                OrdersGrid.SelectedItem is not ProductionOrder selectedOrder)
            {
                MessageBox.Show("Для экспорта в Word выберите ровно ОДИН заказ в таблице!",
                    "Экспорт в Word", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (selectedOrder.Status == "В архиве")
            {
                MessageBox.Show("Архивные заказы в отчёты не включаются!",
                    "Экспорт в Word", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            try
            {
                var bom = JsonConvert.DeserializeObject<List<ProductMaterial>>(await _client.SendCommandAsync("GET_PRODUCT_BOM", selectedOrder.ProductId));
                var processes = JsonConvert.DeserializeObject<List<ProductProcess>>(await _client.SendCommandAsync("GET_PRODUCT_PROCESSES", selectedOrder.ProductId));

                string filePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), $"Report_{selectedOrder.OrderNumber}.docx");

                using (var document = DocX.Create(filePath))
                {
                    if (File.Exists("logo.png"))
                    {
                        var image = document.AddImage("logo.png");
                        var picture = image.CreatePicture(60, 60);
                        var p = document.InsertParagraph();
                        p.Alignment = Alignment.center;
                        p.AppendPicture(picture);
                    }

                    var title = document.InsertParagraph("Аналитический отчет по себестоимости продукции\n");
                    title.FontSize(18).Bold().Alignment = Alignment.center;
                    var date = document.InsertParagraph($"Дата формирования: {DateTime.Now:dd.MM.yyyy}\n\n");
                    date.FontSize(10).Alignment = Alignment.right;

                    document.InsertParagraph($"Заказ №: {selectedOrder.OrderNumber}").Bold();
                    document.InsertParagraph($"Изделие: {selectedOrder.Product?.Name}").Bold();
                    document.InsertParagraph($"Компания-заказчик: {selectedOrder.CompanyName}");
                    document.InsertParagraph($"Количество: {selectedOrder.Quantity} шт.\n");

                    document.InsertParagraph("1. Спецификация материалов").Bold().FontSize(12);
                    var matTable = document.AddTable(bom.Count + 2, 4);
                    matTable.Design = TableDesign.TableGrid;
                    matTable.Rows[0].Cells[0].Paragraphs[0].Append("Материал");
                    matTable.Rows[0].Cells[1].Paragraphs[0].Append("Кол-во");
                    matTable.Rows[0].Cells[2].Paragraphs[0].Append("Цена за ед.");
                    matTable.Rows[0].Cells[3].Paragraphs[0].Append("Сумма");

                    decimal totalMaterialCost = 0;
                    for (int i = 0; i < bom.Count; i++)
                    {
                        var item = bom[i];
                        decimal price = item.Material?.Price ?? 0;
                        decimal sum = item.Quantity * price;
                        totalMaterialCost += sum;
                        matTable.Rows[i + 1].Cells[0].Paragraphs[0].Append(item.Material?.Name ?? "Неизвестно");
                        matTable.Rows[i + 1].Cells[1].Paragraphs[0].Append($"{item.Quantity} {item.Material?.Unit}");
                        matTable.Rows[i + 1].Cells[2].Paragraphs[0].Append($"{price:N2} {item.Material?.Currency}");
                        matTable.Rows[i + 1].Cells[3].Paragraphs[0].Append($"{sum:N2} {item.Material?.Currency}");
                    }
                    matTable.Rows[bom.Count + 1].Cells[2].Paragraphs[0].Append("Итого:").Bold();
                    matTable.Rows[bom.Count + 1].Cells[3].Paragraphs[0].Append($"{totalMaterialCost:N2} руб.").Bold();
                    document.InsertTable(matTable);
                    document.InsertParagraph("\n");

                    document.InsertParagraph("2. Технологический маршрут").Bold().FontSize(12);
                    var procTable = document.AddTable(processes.Count + 2, 4);
                    procTable.Design = TableDesign.TableGrid;
                    procTable.Rows[0].Cells[0].Paragraphs[0].Append("Процесс");
                    procTable.Rows[0].Cells[1].Paragraphs[0].Append("Подразделение");
                    procTable.Rows[0].Cells[2].Paragraphs[0].Append("Время (ч)");
                    procTable.Rows[0].Cells[3].Paragraphs[0].Append("Стоимость");

                    decimal totalProcessCost = 0;
                    for (int i = 0; i < processes.Count; i++)
                    {
                        var item = processes[i];
                        decimal time = item.Process?.StandardTime ?? 0;
                        decimal costPerHour = item.Process?.CostPerHour ?? 0;
                        decimal sum = time * costPerHour;
                        totalProcessCost += sum;
                        procTable.Rows[i + 1].Cells[0].Paragraphs[0].Append(item.Process?.Name ?? "Неизвестно");
                        procTable.Rows[i + 1].Cells[1].Paragraphs[0].Append(item.Process?.Department ?? "");
                        procTable.Rows[i + 1].Cells[2].Paragraphs[0].Append(time.ToString());
                        procTable.Rows[i + 1].Cells[3].Paragraphs[0].Append($"{sum:N2} {item.Process?.Currency}");
                    }
                    procTable.Rows[processes.Count + 1].Cells[2].Paragraphs[0].Append("Итого:").Bold();
                    procTable.Rows[processes.Count + 1].Cells[3].Paragraphs[0].Append($"{totalProcessCost:N2} руб.").Bold();
                    document.InsertTable(procTable);
                    document.InsertParagraph("\n");

                    document.InsertParagraph($"Итоговая полная себестоимость заказа: {selectedOrder.TotalPrice:N2} руб.").Bold().FontSize(14).Alignment = Alignment.right;

                    document.InsertParagraph("\n\n\n");
                    var sigTable = document.AddTable(1, 2);
                    sigTable.Rows[0].Cells[0].Paragraphs[0].Append("Главный экономист: _______________________");
                    sigTable.Rows[0].Cells[1].Paragraphs[0].Append($"Дата: {DateTime.Now:dd.MM.yyyy}");
                    document.InsertTable(sigTable);

                    document.Save();
                }

                MessageBox.Show($"Отчет успешно сформирован!\nФайл сохранен на рабочий стол:\n{filePath}", "Успех");
            }
            catch (Exception ex) { MessageBox.Show("Ошибка при экспорте: " + ex.Message); }
        }
    }
}