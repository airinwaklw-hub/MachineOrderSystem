using System.Collections.Generic;

namespace MachineOrderSystem.DTO
{
    public class CostAnalysisResult
    {
        public string OrderNumber { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public int Quantity { get; set; }

        public decimal TotalPlan { get; set; }
        public decimal TotalFact { get; set; }
        public decimal TotalDeviation { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal TotalMargin { get; set; }

        public decimal HistoricalCost { get; set; }
        public decimal CostDifference { get; set; }
        public decimal DifferencePercent { get; set; }

        public decimal ProductPlannedCost { get; set; } // <-- ПЛАНОВАЯ СЕБЕСТОИМОСТЬ ИЗДЕЛИЯ

        public List<CostAnalysisItem> Items { get; set; } = new();
    }

    public class CostAnalysisItem
    {
        public string Name { get; set; } = string.Empty;
        public decimal PlanAmount { get; set; }
        public decimal FactAmount { get; set; }
        public decimal Deviation => FactAmount - PlanAmount;
        public bool IsOverrun => Deviation > 0;
    }
}