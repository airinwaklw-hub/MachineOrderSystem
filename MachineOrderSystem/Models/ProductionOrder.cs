using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace MachineOrderSystem.Shared.Models
{
    public class ProductionOrder
    {
        public int Id { get; set; } // <-- Должно быть обязательно
        public string? OrderNumber { get; set; }
        public int ProductId { get; set; }
        public Product? Product { get; set; }

        public string? CompanyName { get; set; }
        public int Quantity { get; set; }

        public string? Basis { get; set; }
        public int? ProductionType { get; set; }

        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        public decimal? NormCost { get; set; }
        public decimal? UnitPrice { get; set; }
        public decimal? TotalPrice { get; set; }
        public decimal? FactCost { get; set; }

        public string Status { get; set; } = "Обрабатывается";

        public int CreatedByUserId { get; set; }
        public User? CreatedByUser { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public int WarrantyMonths { get; set; }

        [NotMapped] // <-- EF Core будет игнорировать это свойство
        public List<string> SomeProperty { get; set; }
    }
}