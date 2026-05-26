using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionManagementSystem.Data;
using ProductionManagementSystem.Models;
using ProductionManagementSystem.Services;

namespace ProductionManagementSystem.Controllers.Api;

[ApiController]
[Route("api/products")]
public class ProductsApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public ProductsApiController(ApplicationDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult> GetProducts([FromQuery] string? category)
    {
        var query = _db.Products
            .Where(p => p.ProductMaterials.Any())
            .AsQueryable();
        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(p => p.Category == category);

        var list = await query
            .OrderBy(p => p.Name)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.Category,
                prod_time = p.ProductionTimePerUnit,
                p.MinimalStock
            })
            .ToListAsync();

        return Ok(list);
    }

    [HttpGet("{id}/materials")]
    public async Task<ActionResult> GetProductMaterials(int id)
    {
        var exists = await _db.Products.AnyAsync(p => p.Id == id);
        if (!exists) return NotFound();

        var materials = await _db.ProductMaterials
            .Where(pm => pm.ProductId == id)
            .Include(pm => pm.Material)
            .Select(pm => new
            {
                pm.MaterialId,
                material_name = pm.Material.Name,
                pm.QuantityNeeded,
                unit = pm.Material.UnitOfMeasure,
                available = pm.Material.Quantity
            })
            .ToListAsync();

        return Ok(materials);
    }

    [HttpPost]
    public async Task<ActionResult> Create([FromBody] CreateProductDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return BadRequest("name обязателен");
        if (dto.ProdTime < 1)
            return BadRequest("prod_time — целое число больше 0");
        if (dto.Materials == null || dto.Materials.Count == 0)
            return BadRequest(new { error = ProductMaterialsValidator.RequiredMessage });

        if (dto.Materials.Any(m => m.QuantityNeeded < 1))
            return BadRequest("quantity_needed — целое число больше 0");

        if (await ProductNameValidator.ExistsAsync(_db, dto.Name))
            return Conflict(new { error = ProductNameValidator.DuplicateMessage });

        var (materialsOk, materialsError) = await ProductMaterialsValidator.ValidateMaterialIdsAsync(
            _db, dto.Materials.Select(m => m.MaterialId));
        if (!materialsOk)
            return BadRequest(new { error = materialsError });

        var product = new Product
        {
            Name = dto.Name.Trim(),
            ProductionTimePerUnit = dto.ProdTime,
            Category = dto.Category?.Trim(),
            MinimalStock = 1
        };
        _db.Products.Add(product);

        try
        {
            await _db.SaveChangesAsync();

            foreach (var link in dto.Materials)
            {
                _db.ProductMaterials.Add(new ProductMaterial
                {
                    ProductId = product.Id,
                    MaterialId = link.MaterialId,
                    QuantityNeeded = link.QuantityNeeded
                });
            }

            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Conflict(new { error = ProductNameValidator.DuplicateMessage });
        }

        return CreatedAtAction(nameof(GetProducts), new { id = product.Id }, product);
    }
}
