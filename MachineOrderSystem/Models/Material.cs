namespace MachineOrderSystem.Shared.Models
{
    public class Material
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Unit { get; set; } = "кг";
        public decimal? Price { get; set; }
        public string Currency { get; set; } = "руб.";
    }
}