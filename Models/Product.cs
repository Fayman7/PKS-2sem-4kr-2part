using System.ComponentModel.DataAnnotations;

namespace ProductionManagementSystem.Models;

public class Product
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Наименование обязательно")]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    /// <summary>Технические характеристики в формате JSON.</summary>
    public string? Specifications { get; set; }

    [StringLength(100)]
    public string? Category { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Минимальный запас должен быть целым числом больше 0")]
    public int MinimalStock { get; set; } = 1;

    [Range(1, int.MaxValue, ErrorMessage = "Время производства должно быть целым числом больше 0")]
    public int ProductionTimePerUnit { get; set; } = 1;

    public ICollection<ProductMaterial> ProductMaterials { get; set; } = new List<ProductMaterial>();
    public ICollection<WorkOrder> WorkOrders { get; set; } = new List<WorkOrder>();
}
