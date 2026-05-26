using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionManagementSystem.Data;
using ProductionManagementSystem.Models;
using ProductionManagementSystem.Services;
using ProductionManagementSystem.ViewModels;

namespace ProductionManagementSystem.Controllers;

public class MaterialsController : Controller
{
    private readonly ApplicationDbContext _db;

    public MaterialsController(ApplicationDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var materials = await _db.Materials.OrderBy(m => m.Name).ToListAsync();
        return View(materials);
    }

    public IActionResult Create() => View("Edit", new MaterialFormViewModel());

    public async Task<IActionResult> Edit(int id)
    {
        var m = await _db.Materials.FindAsync(id);
        if (m == null) return NotFound();

        return View(new MaterialFormViewModel
        {
            Id = m.Id,
            Name = m.Name,
            Quantity = m.Quantity,
            UnitOfMeasure = m.UnitOfMeasure,
            MinimalStock = m.MinimalStock
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(MaterialFormViewModel model)
    {
        if (!ModelState.IsValid) return View("Edit", model);

        if (await MaterialNameValidator.ExistsAsync(_db, model.Name, model.Id == 0 ? null : model.Id))
        {
            ModelState.AddModelError(nameof(model.Name), MaterialNameValidator.DuplicateMessage);
            return View("Edit", model);
        }

        Material material;
        if (model.Id == 0)
        {
            material = new Material();
            _db.Materials.Add(material);
        }
        else
        {
            material = await _db.Materials.FindAsync(model.Id) ?? throw new InvalidOperationException();
        }

        material.Name = model.Name.Trim();
        material.Quantity = model.Quantity;
        material.UnitOfMeasure = model.UnitOfMeasure.Trim();
        material.MinimalStock = model.MinimalStock;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(nameof(model.Name), MaterialNameValidator.DuplicateMessage);
            return View("Edit", model);
        }

        TempData["Message"] = "Материал сохранён";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Replenish(int id, int amount)
    {
        var material = await _db.Materials.FindAsync(id);
        if (material == null) return NotFound();

        if (amount < 1) amount = 50;
        material.Quantity += amount;
        await _db.SaveChangesAsync();
        TempData["Message"] = $"Склад пополнен: +{amount}";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var material = await _db.Materials.FindAsync(id);
        if (material == null) return NotFound();

        var used = await _db.ProductMaterials.AnyAsync(pm => pm.MaterialId == id);
        if (used)
        {
            TempData["Error"] = "Материал используется в продуктах и не может быть удалён";
            return RedirectToAction(nameof(Index));
        }

        _db.Materials.Remove(material);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
