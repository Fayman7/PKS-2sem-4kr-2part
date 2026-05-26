using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionManagementSystem.Data;
using ProductionManagementSystem.Models;
using ProductionManagementSystem.Services;

namespace ProductionManagementSystem.Controllers.Api;

[ApiController]
[Route("api/orders")]
public class OrdersApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly ProductionService _production;
    private readonly OrderLifecycleService _lifecycle;

    public OrdersApiController(
        ApplicationDbContext db,
        ProductionService production,
        OrderLifecycleService lifecycle)
    {
        _db = db;
        _production = production;
        _lifecycle = lifecycle;
    }

    [HttpGet]
    public async Task<ActionResult> GetOrders([FromQuery] string? status, [FromQuery] string? date)
    {
        await _lifecycle.CompleteExpiredOrdersAsync();

        var query = _db.WorkOrders
            .Include(w => w.Product)
            .Include(w => w.ProductionLine)
            .AsQueryable();

        if (status?.Equals("active", StringComparison.OrdinalIgnoreCase) == true)
            query = query.Where(w => OrderStatus.ActiveStatuses.Contains(w.Status));

        if (date?.Equals("today", StringComparison.OrdinalIgnoreCase) == true)
        {
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);
            query = query.Where(w => w.StartDate >= today && w.StartDate < tomorrow);
        }

        var list = await query
            .OrderByDescending(w => w.StartDate)
            .Select(w => new
            {
                w.Id,
                product_id = w.ProductId,
                product = w.Product.Name,
                w.Quantity,
                line_id = w.ProductionLineId,
                line = w.ProductionLine != null ? w.ProductionLine.Name : null,
                w.StartDate,
                w.EstimatedEndDate,
                w.Status,
                w.ProgressPercent
            })
            .ToListAsync();

        return Ok(list);
    }

    [HttpPost]
    public async Task<ActionResult> Create([FromBody] CreateOrderDto dto)
    {
        if (dto.Quantity < 1)
            return BadRequest("quantity — целое число больше 0");
        if (dto.LineId < 1)
            return BadRequest("line_id обязателен");

        try
        {
            var order = await _production.CreateOrderAsync(dto.ProductId, dto.Quantity, dto.LineId);
            return CreatedAtAction(nameof(GetDetails), new { id = order.Id }, new
            {
                order.Id,
                order.ProductId,
                order.Quantity,
                order.ProductionLineId,
                order.StartDate,
                order.EstimatedEndDate,
                order.Status
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPut("{id}/progress")]
    public async Task<ActionResult> UpdateProgress(int id, [FromBody] UpdateProgressDto dto)
    {
        var order = await _db.WorkOrders
            .Include(w => w.ProductionLine)
            .FirstOrDefaultAsync(w => w.Id == id);
        if (order == null) return NotFound();

        order.ProgressPercent = Math.Clamp(dto.Percent, 1, 100);
        if (order.ProgressPercent >= 100)
        {
            order.Status = OrderStatus.Completed;
            order.ProgressPercent = 100;
            if (order.ProductionLine != null)
            {
                order.ProductionLine.CurrentWorkOrderId = null;
            }
        }
        else if (order.Status == OrderStatus.Pending && order.ProgressPercent > 0)
        {
            order.Status = OrderStatus.InProgress;
        }

        await _db.SaveChangesAsync();
        return Ok(new { order.Id, order.ProgressPercent, order.Status });
    }

    [HttpGet("{id}/details")]
    public async Task<ActionResult> GetDetails(int id)
    {
        var order = await _db.WorkOrders
            .Include(w => w.Product)
            .ThenInclude(p => p.ProductMaterials)
            .ThenInclude(pm => pm.Material)
            .Include(w => w.ProductionLine)
            .FirstOrDefaultAsync(w => w.Id == id);

        if (order == null) return NotFound();

        var minutes = ProductionService.CalculateProductionMinutes(
            order.Quantity,
            order.Product.ProductionTimePerUnit,
            order.ProductionLine?.EfficiencyFactor ?? 1f);

        return Ok(new
        {
            order.Id,
            product = new { order.Product.Id, order.Product.Name, order.Product.Category },
            order.Quantity,
            line = order.ProductionLine != null
                ? new { order.ProductionLine.Id, order.ProductionLine.Name, order.ProductionLine.EfficiencyFactor }
                : null,
            order.StartDate,
            order.EstimatedEndDate,
            calculated_minutes = minutes,
            order.Status,
            order.ProgressPercent,
            materials = order.Product.ProductMaterials.Select(pm => new
            {
                pm.Material.Name,
                needed_total = pm.QuantityNeeded * order.Quantity,
                pm.QuantityNeeded,
                unit = pm.Material.UnitOfMeasure
            })
        });
    }
}
