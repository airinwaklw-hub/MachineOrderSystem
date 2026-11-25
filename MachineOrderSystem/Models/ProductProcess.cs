namespace MachineOrderSystem.Shared.Models;

public class ProductProcess
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public int ProcessId { get; set; }
    public ProductionProcess? Process { get; set; }
}