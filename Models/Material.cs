using System.ComponentModel.DataAnnotations;

namespace ProductionManagementSystem.Models;

public class Material
{
    public int Id { get; set; }

    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Количество должно быть целым числом больше 0")]
    public int Quantity { get; set; } = 1;

    [Required]
    [StringLength(20)]
    public string UnitOfMeasure { get; set; } = "шт";

    [Range(1, int.MaxValue, ErrorMessage = "Минимальный запас должен быть целым числом больше 0")]
    public int MinimalStock { get; set; } = 1;

    public ICollection<ProductMaterial> ProductMaterials { get; set; } = new List<ProductMaterial>();

    public bool IsLowStock => Quantity <= MinimalStock;
}
