using System.ComponentModel.DataAnnotations;

namespace ProductionManagementSystem.ViewModels;

public class MaterialFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Укажите название")]
    [Display(Name = "Название")]
    public string Name { get; set; } = string.Empty;

    [Required]
    [Range(1, int.MaxValue, ErrorMessage = "Количество — целое число больше 0")]
    [Display(Name = "Текущее количество")]
    public int Quantity { get; set; } = 1;

    [Display(Name = "Единица измерения")]
    public string UnitOfMeasure { get; set; } = "шт";

    [Range(1, int.MaxValue, ErrorMessage = "Минимальный запас — целое число больше 0")]
    [Display(Name = "Минимальный запас")]
    public int MinimalStock { get; set; } = 1;
}
