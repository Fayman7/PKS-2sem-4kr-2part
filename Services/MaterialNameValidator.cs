using Microsoft.EntityFrameworkCore;
using ProductionManagementSystem.Data;

namespace ProductionManagementSystem.Services;

public static class MaterialNameValidator
{
    public const string DuplicateMessage = "Материал с таким названием уже существует";

    public static async Task<bool> ExistsAsync(
        ApplicationDbContext db,
        string name,
        int? excludeMaterialId = null,
        CancellationToken cancellationToken = default)
    {
        var normalized = Normalize(name);
        if (normalized.Length == 0) return false;

        var query = db.Materials.AsQueryable();
        if (excludeMaterialId.HasValue)
            query = query.Where(m => m.Id != excludeMaterialId.Value);

        var names = await query.Select(m => m.Name).ToListAsync(cancellationToken);
        return names.Any(n => Normalize(n) == normalized);
    }

    public static string Normalize(string name) => name.Trim().ToLowerInvariant();
}
