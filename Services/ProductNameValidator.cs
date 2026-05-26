using Microsoft.EntityFrameworkCore;
using ProductionManagementSystem.Data;

namespace ProductionManagementSystem.Services;

public static class ProductNameValidator
{
    public const string DuplicateMessage = "Продукт с таким названием уже существует";

    public static async Task<bool> ExistsAsync(
        ApplicationDbContext db,
        string name,
        int? excludeProductId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = MaterialNameValidator.Normalize(name);
        if (normalized.Length == 0) return false;

        var query = db.Products.AsQueryable();
        if (excludeProductId.HasValue)
            query = query.Where(p => p.Id != excludeProductId.Value);

        var names = await query.Select(p => p.Name).ToListAsync(cancellationToken);
        return names.Any(n => MaterialNameValidator.Normalize(n) == normalized);
    }
}
