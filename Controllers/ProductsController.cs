using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ProductionManagementSystem.Data;
using ProductionManagementSystem.Models;
using ProductionManagementSystem.Services;
using ProductionManagementSystem.ViewModels;

namespace ProductionManagementSystem.Controllers;

public class ProductsController : Controller
{
    private readonly ApplicationDbContext _db;

    public ProductsController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index(string? category, string? search)
    {
        var query = _db.Products.AsQueryable();
        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(p => p.Category == category);

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Name.Contains(search));

        ViewBag.Categories = await _db.Products
            .Where(p => p.Category != null)
            .Select(p => p.Category!)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync();
        ViewBag.Category = category;
        ViewBag.Search = search;

        var products = await query.OrderBy(p => p.Name).ToListAsync();
        return View(products);
    }

    public async Task<IActionResult> Create()
    {
        if (!await _db.Materials.AnyAsync())
        {
            TempData["Error"] = "Сначала добавьте хотя бы один материал на склад";
            return RedirectToAction("Index", "Materials");
        }

        return View("Edit", await BuildFormAsync());
    }

    public async Task<IActionResult> Edit(int id)
    {
        var product = await _db.Products
            .Include(p => p.ProductMaterials)
            .FirstOrDefaultAsync(p => p.Id == id);
        if (product == null) return NotFound();

        return View(await BuildFormAsync(product));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(ProductFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await FillMaterialOptionsAsync(model);
            return View("Edit", model);
        }

        if (await ProductNameValidator.ExistsAsync(_db, model.Name, model.Id == 0 ? null : model.Id))
        {
            ModelState.AddModelError(nameof(model.Name), ProductNameValidator.DuplicateMessage);
            await FillMaterialOptionsAsync(model);
            return View("Edit", model);
        }

        if (!ProductMaterialsValidator.HasValidSelection(model.Materials))
        {
            ModelState.AddModelError(string.Empty, ProductMaterialsValidator.RequiredMessage);
            await FillMaterialOptionsAsync(model);
            return View("Edit", model);
        }

        var selectedMaterials = model.Materials
            .Where(x => x.Selected && x.QuantityNeeded >= 1)
            .ToList();
        var (materialsOk, materialsError) = await ProductMaterialsValidator.ValidateMaterialIdsAsync(
            _db, selectedMaterials.Select(m => m.MaterialId));
        if (!materialsOk)
        {
            ModelState.AddModelError(string.Empty, materialsError!);
            await FillMaterialOptionsAsync(model);
            return View("Edit", model);
        }

        Product product;
        if (model.Id == 0)
        {
            product = new Product();
            _db.Products.Add(product);
        }
        else
        {
            product = await _db.Products
                .Include(p => p.ProductMaterials)
                .FirstOrDefaultAsync(p => p.Id == model.Id) ?? throw new InvalidOperationException();
            _db.ProductMaterials.RemoveRange(product.ProductMaterials);
        }

        product.Name = model.Name.Trim();
        product.Description = model.Description;
        product.Specifications = model.Specifications;
        product.Category = model.Category?.Trim();
        product.MinimalStock = model.MinimalStock;
        product.ProductionTimePerUnit = model.ProductionTimePerUnit;

        try
        {
            await _db.SaveChangesAsync();

            foreach (var m in selectedMaterials)
            {
                _db.ProductMaterials.Add(new ProductMaterial
                {
                    ProductId = product.Id,
                    MaterialId = m.MaterialId,
                    QuantityNeeded = m.QuantityNeeded
                });
            }

            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(nameof(model.Name), ProductNameValidator.DuplicateMessage);
            await FillMaterialOptionsAsync(model);
            return View("Edit", model);
        }

        TempData["Message"] = "Продукт сохранён";
        return RedirectToAction(nameof(Index));
    }

    private async Task<ProductFormViewModel> BuildFormAsync(Product? product = null)
    {
        var allMaterials = await _db.Materials.OrderBy(m => m.Name).ToListAsync();
        var linked = product?.ProductMaterials.ToDictionary(pm => pm.MaterialId, pm => pm.QuantityNeeded)
            ?? new Dictionary<int, int>();

        var vm = new ProductFormViewModel
        {
            Id = product?.Id ?? 0,
            Name = product?.Name ?? string.Empty,
            Description = product?.Description,
            Specifications = product?.Specifications,
            Category = product?.Category,
            MinimalStock = product?.MinimalStock ?? 0,
            ProductionTimePerUnit = product?.ProductionTimePerUnit ?? 30,
            Materials = allMaterials.Select(m => new ProductMaterialInput
            {
                MaterialId = m.Id,
                MaterialName = m.Name,
                Unit = m.UnitOfMeasure,
                Selected = linked.ContainsKey(m.Id),
                QuantityNeeded = linked.GetValueOrDefault(m.Id, 1)
            }).ToList()
        };
        return vm;
    }

    private async Task FillMaterialOptionsAsync(ProductFormViewModel model)
    {
        var all = await _db.Materials.OrderBy(m => m.Name).ToListAsync();
        var existing = model.Materials.ToDictionary(m => m.MaterialId);
        model.Materials = all.Select(m =>
        {
            if (existing.TryGetValue(m.Id, out var e))
                return e;
            return new ProductMaterialInput
            {
                MaterialId = m.Id,
                MaterialName = m.Name,
                Unit = m.UnitOfMeasure
            };
        }).ToList();
    }
}
