using Microsoft.EntityFrameworkCore;
using MachineOrderSystem.Shared.Models;

namespace MachineOrderSystem.Data
{
    public class AppDbContext : DbContext
    {
        // Объявление таблиц
        public DbSet<User> Users { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Material> Materials { get; set; }
        public DbSet<ProductionProcess> ProductionProcesses { get; set; }
        public DbSet<ProductMaterial> ProductMaterials { get; set; }
        public DbSet<ProductProcess> ProductProcesses { get; set; }
        public DbSet<ProductionOrder> ProductionOrders { get; set; }
        public DbSet<CompanySettings> CompanySettings { get; set; }
        public DbSet<CostItem> CostItems { get; set; }
        public DbSet<ActualCost> ActualCosts { get; set; }
        // Настройка подключения
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=MachineOrderSystemDB;Trusted_Connection=True;TrustServerCertificate=True;");
            }
        }


    }
}