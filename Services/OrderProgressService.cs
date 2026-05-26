using ProductionManagementSystem.Models;

namespace ProductionManagementSystem.Services;

public static class OrderProgressService
{
    public static void BeginProduction(WorkOrder order, double totalMinutes)
    {
        order.TotalProductionMinutes = totalMinutes;
        order.CompletedMinutesBeforePause = 0;
        order.ProductionPausedAt = null;
        order.LastResumeAt = DateTime.Now;
        order.ProgressPercent = 1;
    }

    public static bool IsPaused(WorkOrder order, ProductionLine? line) =>
        order.ProductionPausedAt != null || line?.Status == LineStatus.Stopped;

    public static double GetCompletedWorkMinutes(WorkOrder order, ProductionLine? line)
    {
        if (IsPaused(order, line))
            return order.CompletedMinutesBeforePause;

        var completed = order.CompletedMinutesBeforePause;
        if (order.LastResumeAt.HasValue)
            completed += (DateTime.Now - order.LastResumeAt.Value).TotalMinutes;

        return Math.Max(0, completed);
    }

    public static void RecalculateSchedule(
        WorkOrder order,
        ProductionLine line,
        Product product,
        bool updateEndDate = true)
    {
        var completed = GetCompletedWorkMinutes(order, line);
        var fullMinutes = ProductionService.CalculateProductionMinutes(
            order.Quantity,
            product.ProductionTimePerUnit,
            line.EfficiencyFactor);

        var remaining = Math.Max(0, fullMinutes - completed);

        order.TotalProductionMinutes = fullMinutes;
        order.CompletedMinutesBeforePause = completed;
        order.ProgressPercent = fullMinutes > 0
            ? Math.Clamp((int)Math.Round(completed / fullMinutes * 100), 1, 99)
            : 1;

        if (updateEndDate
            && order.Status == OrderStatus.InProgress
            && !IsPaused(order, line))
        {
            order.LastResumeAt = DateTime.Now;
            order.EstimatedEndDate = DateTime.Now.AddMinutes(remaining);
        }
    }

    public static int CalculateProgress(WorkOrder order, ProductionLine? line)
    {
        if (order.Status != OrderStatus.InProgress)
            return order.ProgressPercent;

        if (IsPaused(order, line))
            return order.ProgressPercent;

        EnsureTotals(order, line);

        var completed = GetCompletedWorkMinutes(order, line);

        if (order.TotalProductionMinutes <= 0)
            return order.ProgressPercent;

        var percent = (int)Math.Round(completed / order.TotalProductionMinutes * 100);
        return Math.Clamp(percent, 1, 99);
    }

    public static void Pause(WorkOrder order, ProductionLine line, Product product)
    {
        EnsureTotals(order, line);

        var completed = GetCompletedWorkMinutes(order, line);
        var fullMinutes = ProductionService.CalculateProductionMinutes(
            order.Quantity,
            product.ProductionTimePerUnit,
            line.EfficiencyFactor);

        order.TotalProductionMinutes = fullMinutes;
        order.CompletedMinutesBeforePause = completed;
        order.ProgressPercent = fullMinutes > 0
            ? Math.Clamp((int)Math.Round(completed / fullMinutes * 100), 1, 99)
            : order.ProgressPercent;

        order.ProductionPausedAt = DateTime.Now;
        order.LastResumeAt = null;
    }

    public static void Resume(WorkOrder order, ProductionLine line, Product product)
    {
        order.ProductionPausedAt = null;
        RecalculateSchedule(order, line, product, updateEndDate: true);
    }

    /// <summary>Перенос плановых дат без накопления «лишнего» отработанного времени между нажатиями.</summary>
    public static void RescheduleOrder(WorkOrder order, ProductionLine? line, Product product, DateTime newStartDate)
    {
        var fullMinutes = ProductionService.CalculateProductionMinutes(
            order.Quantity,
            product.ProductionTimePerUnit,
            line?.EfficiencyFactor ?? 1f);

        if (order.Status == OrderStatus.Pending)
        {
            order.StartDate = newStartDate;
            order.EstimatedEndDate = newStartDate.AddMinutes(fullMinutes);
            order.TotalProductionMinutes = fullMinutes;
            order.CompletedMinutesBeforePause = 0;
            order.ProgressPercent = 1;
            order.ProductionPausedAt = null;
            order.LastResumeAt = null;
            return;
        }

        var completed = GetCompletedWorkMinutes(order, line);
        var remaining = Math.Max(0, fullMinutes - completed);

        order.StartDate = newStartDate;
        order.TotalProductionMinutes = fullMinutes;
        order.CompletedMinutesBeforePause = completed;
        order.ProgressPercent = fullMinutes > 0
            ? Math.Clamp((int)Math.Round(completed / fullMinutes * 100), 1, 99)
            : 1;

        if (line != null && !IsPaused(order, line))
        {
            order.LastResumeAt = DateTime.Now;
            order.EstimatedEndDate = DateTime.Now.AddMinutes(remaining);
        }
        else
        {
            order.LastResumeAt = null;
            var plannedEnd = newStartDate.AddMinutes(remaining);
            order.EstimatedEndDate = plannedEnd < DateTime.Now && remaining > 0
                ? DateTime.Now.AddMinutes(remaining)
                : plannedEnd;
        }
    }

    private static void EnsureTotals(WorkOrder order, ProductionLine? line)
    {
        if (order.TotalProductionMinutes > 0) return;

        if (line?.CurrentWorkOrderId == order.Id && line.CurrentWorkOrder?.Product != null)
        {
            order.TotalProductionMinutes = ProductionService.CalculateProductionMinutes(
                order.Quantity,
                line.CurrentWorkOrder.Product.ProductionTimePerUnit,
                line.EfficiencyFactor);
            return;
        }

        var span = (order.EstimatedEndDate - order.StartDate).TotalMinutes;
        order.TotalProductionMinutes = span > 0 ? span : 1;
    }
}
