using MachineOrderSystem.Client.Services;
using System.Windows;
using MachineOrderSystem.Shared.Models;

namespace MachineOrderSystem.Client.View // <-- Должно совпадать с XAML!
{
    public partial class EditMaterialWindow : Window
    {
        private ServerClient _client = new ServerClient();
        private Material _material;

        public EditMaterialWindow(Material material)
        {
            InitializeComponent();
            _material = material;
            NameBox.Text = _material.Name;
            UnitBox.Text = _material.Unit;
            PriceBox.Text = _material.Price.ToString();
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NameBox.Text) || !decimal.TryParse(PriceBox.Text, out decimal price))
            {
                MessageBox.Show("Введите корректные данные!");
                return;
            }

            _material.Name = NameBox.Text;
            _material.Unit = UnitBox.Text;
            _material.Price = price;

            try
            {
                await _client.SendCommandAsync("UPDATE_MATERIAL", _material);
                MessageBox.Show("Материал обновлен!");
                Close();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка: " + ex.Message); }
        }
    }
}