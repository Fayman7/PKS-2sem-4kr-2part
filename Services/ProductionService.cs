using Microsoft.EntityFrameworkCore;
using ProductionManagementSystem.Data;
using ProductionManagementSystem.Models;

namespace ProductionManagementSystem.Services;

public class ProductionService
{
    private readonly ApplicationDbContext _db;

    public ProductionService(ApplicationDbContext db) => _db = db;

    /// <summary>Время (мин) = (Количество × ВремяНаЕдиницу) / КоэффЭффективности.</summary>
    public static double CalculateProductionMinutes(int quantity, int timePerUnit, float efficiencyFactor)
    {
        efficiencyFactor = Math.Clamp(efficiencyFactor, 0.5f, 2.0f);
        return quantity * timePerUnit / efficiencyFactor;
    }

    public async Task<double> CalculateProductionMinutesAsync(int productId, int quantity, int? lineId = null)
    {
        var product = await _db.Products.FindAsync(productId)
            ?? throw new InvalidOperationException("Продукт не найден");

        if (quantity < 1)
            throw new InvalidOperationException("Количество должно быть целым числом больше 0");

        var efficiency = 1f;
        if (lineId.HasValue)
        {
            var line = await _db.ProductionLines.FindAsync(lineId.Value);
            if (line != null) efficiency = line.EfficiencyFactor;
        }

        return CalculateProductionMinutes(quantity, product.ProductionTimePerUnit, efficiency);
    }

    public async Task<(bool Ok, string Message)> CheckMaterialsForOrderAsync(int productId, int quantity)
    {
        if (quantity < 1)
            return (false, "Количество должно быть целым числом больше 0");

        var requirements = await _db.ProductMaterials
            .Include(pm => pm.Material)
            .Where(pm => pm.ProductId == productId)
            .ToListAsync();

        if (requirements.Count == 0)
            return (false, ProductMaterialsValidator.RequiredMessage);

        var shortages = new List<string>();
        foreach (var req in requirements)
        {
            var needed = req.QuantityNeeded * quantity;
            if (req.Material.Quantity < needed)
            {
                shortages.Add(
                    $"{req.Material.Name}: нужно {needed} {req.Material.UnitOfMeasure}, на складе {req.Material.Quantity}");
            }
        }

        if (shortages.Count > 0)
            return (false, "Недостаточно материалов: " + string.Join("; ", shortages));

        return (true, "Материалов достаточно");
    }

    public async Task ReserveMaterialsForOrderAsync(int productId, int quantity)
    {
        var requirements = await _db.ProductMaterials
            .Include(pm => pm.Material)
            .Where(pm => pm.ProductId == productId)
            .ToListAsync();

        foreach (var req in requirements)
        {
            req.Material.Quantity -= req.QuantityNeeded * quantity;
        }

        await _db.SaveChangesAsync();
    }

    public async Task<WorkOrder> CreateOrderAsync(int productId, int quantity, int lineId, DateTime? startDate = null)
    {
        if (quantity < 1)
            throw new InvalidOperationException("Количество должно быть целым числом больше 0");

        if (lineId < 1)
            throw new InvalidOperationException("Необходимо выбрать производственную линию");

        var product = await _db.Products
            .Include(p => p.ProductMaterials)
            .FirstOrDefaultAsync(p => p.Id == productId)
            ?? throw new InvalidOperationException("Продукт не найден");

        if (product.ProductMaterials.Count == 0)
            throw new InvalidOperationException(ProductMaterialsValidator.RequiredMessage);

        var (ok, message) = await CheckMaterialsForOrderAsync(productId, quantity);
        if (!ok) throw new InvalidOperationException(message);

        var line = await _db.ProductionLines.FindAsync(lineId)
            ?? throw new InvalidOperationException("Линия не найдена");
        if (line.Status != LineStatus.Active)
            throw new InvalidOperationException("Линия должна быть включена");

        var start = startDate ?? DateTime.Now;
        var minutes = await CalculateProductionMinutesAsync(productId, quantity, lineId);
        var order = new WorkOrder
        {
            ProductId = productId,
            ProductionLineId = lineId,
            Quantity = quantity,
            StartDate = start,
            EstimatedEndDate = start.AddMinutes(minutes),
            Status = OrderStatus.Pending,
            ProgressPercent = 1
        };

        _db.WorkOrders.Add(order);
        await _db.SaveChangesAsync();
        await ReserveMaterialsForOrderAsync(productId, quantity);

        return order;
    }
}
