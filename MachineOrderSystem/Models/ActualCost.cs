namespace MachineOrderSystem.Shared.Models;

public class ActualCost
{
    public int Id { get; set; }
    public int ProductionOrderId { get; set; }
    public int CostItemId { get; set; }
    public decimal Amount { get; set; }
    public DateTime RecordedAt { get; set; } = DateTime.Now;
}