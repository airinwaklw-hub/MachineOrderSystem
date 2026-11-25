namespace MachineOrderSystem.Shared.Models
{
    public class Product
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public string Unit { get; set; } = "шт";
        public decimal NormPrice { get; set; }
        public string Currency { get; set; } = "руб.";
        public decimal? HistoricalCost { get; set; }
        public decimal? PlannedCost { get; set; }
    }
}