using Microsoft.EntityFrameworkCore;
using ProductionManagementSystem.Data;
using ProductionManagementSystem.ViewModels;

namespace ProductionManagementSystem.Services;

public static class ProductMaterialsValidator
{
    public const string RequiredMessage = "Продукт должен содержать хотя бы один материал";

    public static bool HasValidSelection(IEnumerable<ProductMaterialInput> materials) =>
        materials.Any(m => m.Selected && m.QuantityNeeded >= 1);

    public static async Task<(bool Ok, string? Error)> ValidateMaterialIdsAsync(
        ApplicationDbContext db,
        IEnumerable<int> materialIds,
        CancellationToken cancellationToken = default)
    {
        var ids = materialIds.Distinct().ToList();
        if (ids.Count == 0)
            return (false, RequiredMessage);

        var existing = await db.Materials.CountAsync(m => ids.Contains(m.Id), cancellationToken);
        if (existing != ids.Count)
            return (false, "Указан несуществующий материал");

        return (true, null);
    }
}
