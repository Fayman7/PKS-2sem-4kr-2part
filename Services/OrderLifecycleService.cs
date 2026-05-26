using Microsoft.EntityFrameworkCore;
using ProductionManagementSystem.Data;
using ProductionManagementSystem.Models;

namespace ProductionManagementSystem.Services;

public class OrderLifecycleService
{
    public const string LineRequiredToStartMessage =
        "Заказ без заранее выбранной производственной линии нельзя запустить";

    private readonly ApplicationDbContext _db;

    public OrderLifecycleService(ApplicationDbContext db) => _db = db;

    public async Task SyncActiveOrdersProgressAsync(CancellationToken cancellationToken = default)
    {
        var active = await _db.WorkOrders
            .Include(w => w.ProductionLine)
            .Where(w => w.Status == OrderStatus.InProgress)
            .ToListAsync(cancellationToken);

        foreach (var order in active)
        {
            if (OrderProgressService.IsPaused(order, order.ProductionLine))
                continue;

            order.ProgressPercent = OrderProgressService.CalculateProgress(order, order.ProductionLine);
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Завершает заказы в работе, у которых истёк расчётный срок (не на паузе).</summary>
    public async Task<int> CompleteExpiredOrdersAsync(CancellationToken cancellationToken = default)
    {
        await SyncActiveOrdersProgressAsync(cancellationToken);

        var now = DateTime.Now;
        var expired = await _db.WorkOrders
            .Include(w => w.ProductionLine)
            .Where(w => w.Status == OrderStatus.InProgress
                        && w.ProductionPausedAt == null
                        && w.EstimatedEndDate <= now)
            .ToListAsync(cancellationToken);

        expired = expired
            .Where(w => w.ProductionLine == null || w.ProductionLine.Status == LineStatus.Active)
            .ToList();

        if (expired.Count == 0) return 0;

        foreach (var order in expired)
        {
            order.Status = OrderStatus.Completed;
            order.ProgressPercent = 100;
            order.ProductionPausedAt = null;
            order.LastResumeAt = null;

            if (order.ProductionLine != null && order.ProductionLine.CurrentWorkOrderId == order.Id)
                order.ProductionLine.CurrentWorkOrderId = null;
        }

        await _db.SaveChangesAsync(cancellationToken);
        return expired.Count;
    }

    public async Task<WorkOrder> AssignPendingOrderToLineAsync(int lineId, int workOrderId)
    {
        var line = await _db.ProductionLines.FindAsync([lineId], CancellationToken.None)
            ?? throw new InvalidOperationException("Линия не найдена");

        if (line.Status != LineStatus.Active)
            throw new InvalidOperationException("Линия должна быть включена");

        if (line.CurrentWorkOrderId != null)
            throw new InvalidOperationException("На линии уже выполняется заказ");

        var order = await _db.WorkOrders
            .Include(w => w.Product)
            .FirstOrDefaultAsync(w => w.Id == workOrderId)
            ?? throw new InvalidOperationException("Заказ не найден");

        if (order.Status != OrderStatus.Pending)
            throw new InvalidOperationException("Можно выбрать только заказ в статусе «Ожидает»");

        if (!order.ProductionLineId.HasValue)
            throw new InvalidOperationException(LineRequiredToStartMessage);

        if (order.ProductionLineId != lineId)
            throw new InvalidOperationException("Заказ назначен на другую линию");

        var minutes = ProductionService.CalculateProductionMinutes(
            order.Quantity,
            order.Product.ProductionTimePerUnit,
            line.EfficiencyFactor);

        order.Status = OrderStatus.InProgress;
        order.StartDate = DateTime.Now;
        order.EstimatedEndDate = DateTime.Now.AddMinutes(minutes);
        OrderProgressService.BeginProduction(order, minutes);

        line.CurrentWorkOrderId = order.Id;

        await _db.SaveChangesAsync();
        return order;
    }
}
