using MachineOrderSystem.Client.Services;
using System.Windows;
using MachineOrderSystem.Shared.Models;

namespace MachineOrderSystem.Client.View // <-- Должно совпадать с XAML!
{
    public partial class EditMaterialWindow : Window
    {
        private ServerClient _client = new ServerClient();
        private Material _material;
        private readonly bool _canEditPrice;

        public EditMaterialWindow(Material material, bool canEditPrice = true)
        {
            InitializeComponent();
            _material = material;
            _canEditPrice = canEditPrice;
            if (!_canEditPrice)
            {
                // Администратор видит цену, но изменить её может только экономист
                PriceBox.IsEnabled = false;
                PriceBox.ToolTip = "Цену устанавливает экономист";
            }
            NameBox.Text = _material.Name;
            UnitBox.Text = _material.Unit;
            PriceBox.Text = _material.Price.ToString();
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            decimal price = (decimal)_material.Price;
            if (string.IsNullOrWhiteSpace(NameBox.Text) ||
                (_canEditPrice && !decimal.TryParse(PriceBox.Text, out price)))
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