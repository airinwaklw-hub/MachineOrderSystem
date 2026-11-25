namespace MachineOrderSystem.Shared.Models;

public class CostItem
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public CostType Type { get; set; }
}

public enum CostType
{
    Material = 0,
    Labor = 1,
    Overhead = 2
}