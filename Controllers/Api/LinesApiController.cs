using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionManagementSystem.Data;
using ProductionManagementSystem.Models;

namespace ProductionManagementSystem.Controllers.Api;

[ApiController]
[Route("api/lines")]
public class LinesApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public LinesApiController(ApplicationDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult> GetLines([FromQuery] bool available = false)
    {
        var query = _db.ProductionLines
            .Include(l => l.CurrentWorkOrder)
            .ThenInclude(w => w!.Product)
            .AsQueryable();

        if (available)
            query = query.Where(l => l.Status == LineStatus.Active && l.CurrentWorkOrderId == null);

        var list = await query.Select(l => new
        {
            l.Id,
            l.Name,
            l.Status,
            efficiency = l.EfficiencyFactor,
            l.CurrentWorkOrderId,
            current_product = l.CurrentWorkOrder != null ? l.CurrentWorkOrder.Product.Name : null,
            progress = l.CurrentWorkOrder != null ? l.CurrentWorkOrder.ProgressPercent : (int?)null
        }).ToListAsync();

        return Ok(list);
    }

    [HttpPut("{id}/status")]
    public async Task<ActionResult> UpdateStatus(int id, [FromBody] UpdateLineStatusDto dto)
    {
        var line = await _db.ProductionLines.FindAsync(id);
        if (line == null) return NotFound();

        var status = dto.Status?.Trim();
        if (status != LineStatus.Active && status != LineStatus.Stopped)
            return BadRequest("status должен быть Active или Stopped");

        line.Status = status!;
        await _db.SaveChangesAsync();
        return Ok(new { line.Id, line.Status });
    }

    [HttpGet("{id}/schedule")]
    public async Task<ActionResult> GetSchedule(int id)
    {
        var line = await _db.ProductionLines.FindAsync(id);
        if (line == null) return NotFound();

        var orders = await _db.WorkOrders
            .Where(w => w.ProductionLineId == id && w.Status != OrderStatus.Cancelled)
            .Include(w => w.Product)
            .OrderBy(w => w.StartDate)
            .Select(w => new
            {
                w.Id,
                product = w.Product.Name,
                w.Quantity,
                w.StartDate,
                w.EstimatedEndDate,
                w.Status,
                w.ProgressPercent
            })
            .ToListAsync();

        return Ok(new { line_id = id, line_name = line.Name, orders });
    }
}
