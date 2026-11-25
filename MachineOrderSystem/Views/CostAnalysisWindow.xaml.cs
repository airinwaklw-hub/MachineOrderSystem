using System;
using System.Collections.Generic;
using System.Windows;
using Newtonsoft.Json;
using MachineOrderSystem.Client.Services;
using MachineOrderSystem.Shared.Models;
using MachineOrderSystem.DTO;

namespace MachineOrderSystem.Client.Views
{
    public partial class CostAnalysisWindow : Window
    {
        private ServerClient _client = new ServerClient();

        public CostAnalysisWindow()
        {
            InitializeComponent();
            Loaded += (s, e) => LoadOrders();
        }

        private async void LoadOrders()
        {
            try
            {
                OrderCombo.ItemsSource = JsonConvert.DeserializeObject<List<ProductionOrder>>(await _client.SendCommandAsync("GET_ORDERS"));
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void OrderCombo_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            PlanTotalText.Text = "0"; FactTotalText.Text = "0"; DeviationTotalText.Text = "0";
            MarginTotalText.Text = "0"; HistoryCostText.Text = "0"; HistoryDiffText.Text = "";
            ProductPlanText.Text = "0";
            AnalysisGrid.ItemsSource = null;
        }

        private async void Calculate_Click(object sender, RoutedEventArgs e)
        {
            if (OrderCombo.SelectedItem is not ProductionOrder selectedOrder)
            {
                MessageBox.Show("Выберите заказ!"); return;
            }

            try
            {
                var req = new ServerRequest { Command = "GET_FULL_COST_ANALYSIS", Data = JsonConvert.SerializeObject(selectedOrder.Id) };
                var resp = await _client.SendAsync(req);

                if (resp != null && resp.Success)
                {
                    var result = JsonConvert.DeserializeObject<CostAnalysisResult>(resp.Data);

                    PlanTotalText.Text = $"{result.TotalPlan:N0}";
                    FactTotalText.Text = $"{result.TotalFact:N0}";
                    DeviationTotalText.Text = $"{result.TotalDeviation:N0}";
                    MarginTotalText.Text = $"{result.TotalMargin:N0}";

                    DeviationTotalText.Foreground = result.TotalDeviation > 0 ? System.Windows.Media.Brushes.Red :
                                                     result.TotalDeviation < 0 ? System.Windows.Media.Brushes.Green : System.Windows.Media.Brushes.Black;

                    HistoryCostText.Text = $"{result.HistoricalCost:N0}";
                    if (result.HistoricalCost > 0)
                    {
                        HistoryDiffText.Text = result.CostDifference > 0 ? $"📈 +{result.CostDifference:N0} ({result.DifferencePercent:F1}%)" : $"📉 {result.CostDifference:N0} ({result.DifferencePercent:F1}%)";
                        HistoryDiffText.Foreground = result.CostDifference > 0 ? System.Windows.Media.Brushes.Red : System.Windows.Media.Brushes.Green;
                    }

                    ProductPlanText.Text = $"{result.ProductPlannedCost:N0}"; // <-- Плановая себестоимость

                    AnalysisGrid.ItemsSource = result.Items;
                }
                else MessageBox.Show(resp?.Message ?? "Ошибка");
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }
    }
}