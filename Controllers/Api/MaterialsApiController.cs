using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionManagementSystem.Data;
using ProductionManagementSystem.Models;
using ProductionManagementSystem.Services;

namespace ProductionManagementSystem.Controllers.Api;

[ApiController]
[Route("api/materials")]
public class MaterialsApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public MaterialsApiController(ApplicationDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<object>>> GetMaterials([FromQuery] bool low_stock = false)
    {
        var query = _db.Materials.AsQueryable();
        if (low_stock)
            query = query.Where(m => m.Quantity <= m.MinimalStock);

        var list = await query
            .OrderBy(m => m.Name)
            .Select(m => new
            {
                m.Id,
                m.Name,
                m.Quantity,
                unit = m.UnitOfMeasure,
                min_stock = m.MinimalStock,
                low_stock = m.Quantity <= m.MinimalStock
            })
            .ToListAsync();

        return Ok(list);
    }

    [HttpPost]
    public async Task<ActionResult> Create([FromBody] CreateMaterialDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return BadRequest("name обязателен");
        if (dto.Quantity < 1 || dto.MinStock < 1)
            return BadRequest("quantity и min_stock — целые числа больше 0");

        if (await MaterialNameValidator.ExistsAsync(_db, dto.Name))
            return Conflict(new { error = MaterialNameValidator.DuplicateMessage });

        var material = new Material
        {
            Name = dto.Name.Trim(),
            Quantity = dto.Quantity,
            UnitOfMeasure = string.IsNullOrWhiteSpace(dto.Unit) ? "шт" : dto.Unit.Trim(),
            MinimalStock = dto.MinStock
        };
        _db.Materials.Add(material);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Conflict(new { error = MaterialNameValidator.DuplicateMessage });
        }

        return CreatedAtAction(nameof(GetMaterials), new { id = material.Id }, new { material.Id, material.Name });
    }

    [HttpPut("{id}/stock")]
    public async Task<ActionResult> UpdateStock(int id, [FromBody] UpdateStockDto dto)
    {
        var material = await _db.Materials.FindAsync(id);
        if (material == null) return NotFound();
        if (dto.Amount < 1)
            return BadRequest("amount — целое число больше 0");

        material.Quantity = dto.Amount;
        await _db.SaveChangesAsync();
        return Ok(new { material.Id, material.Quantity });
    }
}
