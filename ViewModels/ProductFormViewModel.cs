using System.ComponentModel.DataAnnotations;

namespace ProductionManagementSystem.ViewModels;

public class ProductFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Укажите наименование")]
    [Display(Name = "Наименование")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Описание")]
    public string? Description { get; set; }

    [Display(Name = "Характеристики (JSON)")]
    public string? Specifications { get; set; }

    [Display(Name = "Категория")]
    public string? Category { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Мин. запас — целое число больше 0")]
    [Display(Name = "Мин. запас на складе")]
    public int MinimalStock { get; set; } = 1;

    [Required]
    [Range(1, 10000, ErrorMessage = "Время производства — целое число больше 0")]
    [Display(Name = "Время производства (мин/шт)")]
    public int ProductionTimePerUnit { get; set; } = 30;

    public List<ProductMaterialInput> Materials { get; set; } = new();
}

public class ProductMaterialInput
{
    public int MaterialId { get; set; }
    public string MaterialName { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public bool Selected { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Количество — целое число больше 0")]
    public int QuantityNeeded { get; set; } = 1;
}
