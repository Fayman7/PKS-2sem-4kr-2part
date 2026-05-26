using System.ComponentModel.DataAnnotations;

namespace ProductionManagementSystem.Models;

public class ProductMaterial
{
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public int MaterialId { get; set; }
    public Material Material { get; set; } = null!;

    [Range(1, int.MaxValue, ErrorMessage = "Количество материала должно быть целым числом больше 0")]
    public int QuantityNeeded { get; set; } = 1;
}
