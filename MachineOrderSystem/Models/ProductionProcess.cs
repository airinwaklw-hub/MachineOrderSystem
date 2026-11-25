public class ProductionProcess
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public decimal? StandardTime { get; set; } // <--- ?
    public decimal? CostPerHour { get; set; }  // <--- ?
    public string Currency { get; set; } = "руб.";
}