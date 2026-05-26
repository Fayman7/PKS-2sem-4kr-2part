using ProductionManagementSystem.Models;
using ProductionManagementSystem.Services;

namespace ProductionManagementSystem.Data;

public static class SeedData
{
    public static void Initialize(ApplicationDbContext db)
    {
        if (db.Products.Any()) return;

        var materials = new[]
        {
            new Material { Name = "Сталь листовая", Quantity = 500, UnitOfMeasure = "кг", MinimalStock = 100 },
            new Material { Name = "Болты M8", Quantity = 50, UnitOfMeasure = "шт", MinimalStock = 200 },
            new Material { Name = "Краска эмаль", Quantity = 80, UnitOfMeasure = "литр", MinimalStock = 20 },
            new Material { Name = "Пластик ABS", Quantity = 300, UnitOfMeasure = "кг", MinimalStock = 50 }
        };
        db.Materials.AddRange(materials);
        db.SaveChanges();

        var products = new[]
        {
            new Product
            {
                Name = "Корпус устройства A1",
                Description = "Металлический корпус",
                Category = "Корпуса",
                MinimalStock = 10,
                ProductionTimePerUnit = 45,
                Specifications = """{"material":"steel","weight_kg":3}"""
            },
            new Product
            {
                Name = "Панель управления B2",
                Description = "Пластиковая панель с креплением",
                Category = "Панели",
                MinimalStock = 15,
                ProductionTimePerUnit = 30,
                Specifications = """{"color":"black","slots":4}"""
            },
            new Product
            {
                Name = "Сборка C3",
                Description = "Готовая сборка",
                Category = "Сборки",
                MinimalStock = 5,
                ProductionTimePerUnit = 90,
                Specifications = """{"certification":"ISO9001"}"""
            }
        };
        db.Products.AddRange(products);
        db.SaveChanges();

        db.ProductMaterials.AddRange(
            new ProductMaterial { ProductId = 1, MaterialId = 1, QuantityNeeded = 3 },
            new ProductMaterial { ProductId = 1, MaterialId = 2, QuantityNeeded = 8 },
            new ProductMaterial { ProductId = 1, MaterialId = 3, QuantityNeeded = 1 },
            new ProductMaterial { ProductId = 2, MaterialId = 4, QuantityNeeded = 2 },
            new ProductMaterial { ProductId = 2, MaterialId = 2, QuantityNeeded = 4 },
            new ProductMaterial { ProductId = 3, MaterialId = 1, QuantityNeeded = 3 },
            new ProductMaterial { ProductId = 3, MaterialId = 4, QuantityNeeded = 1 },
            new ProductMaterial { ProductId = 3, MaterialId = 2, QuantityNeeded = 12 }
        );
        db.SaveChanges();

        var lines = new[]
        {
            new ProductionLine { Name = "Линия 1", Status = LineStatus.Active, EfficiencyFactor = 1.0f },
            new ProductionLine { Name = "Линия 2", Status = LineStatus.Active, EfficiencyFactor = 1.2f },
            new ProductionLine { Name = "Линия 3", Status = LineStatus.Stopped, EfficiencyFactor = 0.9f }
        };
        db.ProductionLines.AddRange(lines);
        db.SaveChanges();

        var start = DateTime.Today.AddHours(8);
        var inProgressMinutes = ProductionService.CalculateProductionMinutes(20, 45, 1f);
        var inProgressEnd = start.AddMinutes(inProgressMinutes);
        db.WorkOrders.AddRange(
            new WorkOrder
            {
                ProductId = 1,
                ProductionLineId = 1,
                Quantity = 20,
                StartDate = start,
                EstimatedEndDate = inProgressEnd,
                Status = OrderStatus.InProgress,
                ProgressPercent = 35,
                TotalProductionMinutes = inProgressMinutes,
                CompletedMinutesBeforePause = inProgressMinutes * 0.35,
                LastResumeAt = start
            },
            new WorkOrder
            {
                ProductId = 2,
                ProductionLineId = 2,
                Quantity = 10,
                StartDate = DateTime.Today.AddDays(1).AddHours(9),
                EstimatedEndDate = DateTime.Today.AddDays(1).AddHours(14),
                Status = OrderStatus.Pending,
                ProgressPercent = 1
            },
            new WorkOrder
            {
                ProductId = 3,
                ProductionLineId = 2,
                Quantity = 5,
                StartDate = DateTime.Today.AddDays(2).AddHours(8),
                EstimatedEndDate = DateTime.Today.AddDays(2).AddHours(16),
                Status = OrderStatus.Pending,
                ProgressPercent = 1
            }
        );
        db.SaveChanges();

        var order = db.WorkOrders.First(w => w.Status == OrderStatus.InProgress);
        var line1 = db.ProductionLines.First(l => l.Id == 1);
        line1.CurrentWorkOrderId = order.Id;
        db.SaveChanges();
    }
}
