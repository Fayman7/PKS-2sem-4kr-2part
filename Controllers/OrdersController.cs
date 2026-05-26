using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ProductionManagementSystem.Data;
using ProductionManagementSystem.Models;
using ProductionManagementSystem.Services;
using ProductionManagementSystem.ViewModels;

namespace ProductionManagementSystem.Controllers;

public class OrdersController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly ProductionService _production;

    public OrdersController(ApplicationDbContext db, ProductionService production)
    {
        _db = db;
        _production = production;
    }

    public async Task<IActionResult> Index()
    {
        var orders = await _db.WorkOrders
            .Include(w => w.Product)
            .Include(w => w.ProductionLine)
            .OrderByDescending(w => w.Id)
            .Select(w => new OrderListItemViewModel
            {
                Id = w.Id,
                ProductName = w.Product.Name,
                Quantity = w.Quantity,
                Status = w.Status,
                EstimatedEndDate = w.EstimatedEndDate,
                ProgressPercent = w.ProgressPercent,
                ProductionLineId = w.ProductionLineId,
                ProductionLineName = w.ProductionLine != null ? w.ProductionLine.Name : null
            })
            .ToListAsync();

        return View(orders);
    }

    public async Task<IActionResult> Create()
    {
        await LoadSelectListsAsync();
        return View(new OrderFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(OrderFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await LoadSelectListsAsync();
            return View(model);
        }

        try
        {
            await _production.CreateOrderAsync(model.ProductId, model.Quantity, model.ProductionLineId, model.StartDate);
            TempData["Message"] = "Заказ создан";
            return RedirectToAction(nameof(Index));
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await LoadSelectListsAsync();
            var product = await _db.Products.FindAsync(model.ProductId);
            model.ProductionTimePerUnit = product?.ProductionTimePerUnit ?? 0;
            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Start(int id)
    {
        var order = await _db.WorkOrders
            .Include(w => w.Product)
            .Include(w => w.ProductionLine)
            .FirstOrDefaultAsync(w => w.Id == id);
        if (order == null) return NotFound();

        if (order.Status == OrderStatus.Cancelled || order.Status == OrderStatus.Completed)
        {
            TempData["Error"] = "Заказ нельзя запустить";
            return RedirectToAction(nameof(Index));
        }

        if (!order.ProductionLineId.HasValue)
        {
            TempData["Error"] = OrderLifecycleService.LineRequiredToStartMessage;
            return RedirectToAction(nameof(Index));
        }

        var line = order.ProductionLine
            ?? await _db.ProductionLines.FindAsync(order.ProductionLineId.Value);
        if (line == null)
        {
            TempData["Error"] = "Указанная линия не найдена";
            return RedirectToAction(nameof(Index));
        }

        if (line.CurrentWorkOrderId != null && line.CurrentWorkOrderId != order.Id)
        {
            TempData["Error"] = "На линии уже выполняется другой заказ";
            return RedirectToAction(nameof(Index));
        }

        var minutes = ProductionService.CalculateProductionMinutes(
            order.Quantity,
            order.Product.ProductionTimePerUnit,
            line.EfficiencyFactor);

        order.Status = OrderStatus.InProgress;
        order.StartDate = DateTime.Now;
        order.EstimatedEndDate = DateTime.Now.AddMinutes(minutes);
        OrderProgressService.BeginProduction(order, minutes);

        line.Status = LineStatus.Active;
        line.CurrentWorkOrderId = order.Id;

        await _db.SaveChangesAsync();
        TempData["Message"] = "Заказ запущен в производство";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var order = await _db.WorkOrders
            .Include(w => w.ProductionLine)
            .FirstOrDefaultAsync(w => w.Id == id);
        if (order == null) return NotFound();

        order.Status = OrderStatus.Cancelled;
        if (order.ProductionLine != null && order.ProductionLine.CurrentWorkOrderId == order.Id)
            order.ProductionLine.CurrentWorkOrderId = null;

        await _db.SaveChangesAsync();
        TempData["Message"] = "Заказ отменён";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Calculate(int productId, int quantity, int? lineId)
    {
        if (quantity < 1)
            return BadRequest(new { error = "Количество должно быть целым числом больше 0" });

        try
        {
            var minutes = await _production.CalculateProductionMinutesAsync(productId, quantity, lineId);
            var (ok, msg) = await _production.CheckMaterialsForOrderAsync(productId, quantity);
            var product = await _db.Products.FindAsync(productId);
            return Json(new
            {
                productionTimePerUnit = product?.ProductionTimePerUnit,
                minutes = Math.Round(minutes, 2),
                endDate = DateTime.Now.AddMinutes(minutes).ToString("yyyy-MM-ddTHH:mm"),
                materialsOk = ok,
                materialsMessage = msg
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    private async Task LoadSelectListsAsync()
    {
        ViewBag.Products = new SelectList(
            await _db.Products
                .Where(p => p.ProductMaterials.Any())
                .OrderBy(p => p.Name)
                .Select(p => new { p.Id, p.Name, p.ProductionTimePerUnit })
                .ToListAsync(),
            "Id", "Name");

        ViewBag.Lines = new SelectList(
            await _db.ProductionLines
                .Where(l => l.Status == LineStatus.Active)
                .OrderBy(l => l.Name)
                .Select(l => new { l.Id, l.Name })
                .ToListAsync(),
            "Id", "Name");
    }
}
