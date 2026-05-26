using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ProductionManagementSystem.Data;
using ProductionManagementSystem.Models;
using ProductionManagementSystem.Services;
using ProductionManagementSystem.ViewModels;

namespace ProductionManagementSystem.Controllers;

public class LinesController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly OrderLifecycleService _lifecycle;

    public LinesController(ApplicationDbContext db, OrderLifecycleService lifecycle)
    {
        _db = db;
        _lifecycle = lifecycle;
    }

    public async Task<IActionResult> Index()
    {
        var lines = await _db.ProductionLines
            .Include(l => l.CurrentWorkOrder)
            .ThenInclude(w => w!.Product)
            .OrderBy(l => l.Id)
            .ToListAsync();

        var pendingOrders = await _db.WorkOrders
            .Where(w => w.Status == OrderStatus.Pending && w.ProductionLineId != null)
            .Include(w => w.Product)
            .OrderBy(w => w.Id)
            .Select(w => new PendingOrderOption
            {
                Id = w.Id,
                ProductionLineId = w.ProductionLineId,
                Display = $"#{w.Id} — {w.Product.Name} × {w.Quantity} (до {w.EstimatedEndDate:dd.MM HH:mm})"
            })
            .ToListAsync();

        var vm = new List<LinePanelViewModel>();
        foreach (var line in lines)
        {
            var schedule = await _db.WorkOrders
                .Where(w => w.ProductionLineId == line.Id && w.Status != OrderStatus.Cancelled)
                .Include(w => w.Product)
                .OrderBy(w => w.StartDate)
                .Select(w => new LineScheduleItem
                {
                    OrderId = w.Id,
                    ProductName = w.Product.Name,
                    Quantity = w.Quantity,
                    StartDate = w.StartDate,
                    EstimatedEndDate = w.EstimatedEndDate,
                    Status = w.Status
                })
                .ToListAsync();

            vm.Add(new LinePanelViewModel
            {
                Id = line.Id,
                Name = line.Name,
                Status = line.Status,
                EfficiencyFactor = line.EfficiencyFactor,
                CurrentProductName = line.CurrentWorkOrder?.Product?.Name,
                CurrentOrderId = line.CurrentWorkOrderId,
                ProgressPercent = line.CurrentWorkOrder != null
                    ? OrderProgressService.CalculateProgress(line.CurrentWorkOrder, line)
                    : 1,
                Schedule = schedule
            });
        }

        ViewBag.PendingOrders = pendingOrders;

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StartLine(StartLineViewModel model)
    {
        try
        {
            await _lifecycle.AssignPendingOrderToLineAsync(model.LineId, model.WorkOrderId);
            TempData["Message"] = "Линия запущена с выбранным заказом";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Stop(int id)
    {
        var line = await _db.ProductionLines
            .Include(l => l.CurrentWorkOrder)
            .ThenInclude(w => w!.Product)
            .FirstOrDefaultAsync(l => l.Id == id);
        if (line == null) return NotFound();

        line.Status = LineStatus.Stopped;

        if (line.CurrentWorkOrder is { Status: OrderStatus.InProgress, Product: not null } order)
            OrderProgressService.Pause(order, line, order.Product);

        await _db.SaveChangesAsync();
        TempData["Message"] = "Линия остановлена, прогресс заказа приостановлен";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Activate(int id)
    {
        var line = await _db.ProductionLines
            .Include(l => l.CurrentWorkOrder)
            .ThenInclude(w => w!.Product)
            .FirstOrDefaultAsync(l => l.Id == id);
        if (line == null) return NotFound();

        line.Status = LineStatus.Active;

        if (line.CurrentWorkOrder is { Status: OrderStatus.InProgress, Product: not null } order)
            OrderProgressService.Resume(order, line, order.Product);

        await _db.SaveChangesAsync();
        TempData["Message"] = "Линия включена, производство продолжено";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetEfficiency(LineEfficiencyViewModel model)
    {
        var line = await _db.ProductionLines
            .Include(l => l.CurrentWorkOrder)
            .ThenInclude(w => w!.Product)
            .FirstOrDefaultAsync(l => l.Id == model.Id);
        if (line == null) return NotFound();

        line.EfficiencyFactor = Math.Clamp(model.EfficiencyFactor, 0.5f, 2.0f);

        if (line.CurrentWorkOrder is { Status: OrderStatus.InProgress, Product: not null } order)
        {
            OrderProgressService.RecalculateSchedule(
                order,
                line,
                order.Product,
                updateEndDate: !OrderProgressService.IsPaused(order, line));
        }

        await _db.SaveChangesAsync();
        TempData["Message"] = "Коэффициент эффективности обновлён";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reschedule(RescheduleViewModel model)
    {
        var order = await _db.WorkOrders
            .Include(w => w.Product)
            .FirstOrDefaultAsync(w => w.Id == model.OrderId && w.ProductionLineId == model.LineId);
        if (order == null) return NotFound();

        if (order.Status == OrderStatus.Completed || order.Status == OrderStatus.Cancelled)
        {
            TempData["Error"] = "Нельзя перенести завершённый или отменённый заказ";
            return RedirectToAction(nameof(Index));
        }

        var line = await _db.ProductionLines.FindAsync(model.LineId);
        OrderProgressService.RescheduleOrder(order, line, order.Product, model.NewStartDate);

        await _db.SaveChangesAsync();
        TempData["Message"] = "Срок заказа перенесён";
        return RedirectToAction(nameof(Index));
    }
}
