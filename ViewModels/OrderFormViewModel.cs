using System.ComponentModel.DataAnnotations;
using ProductionManagementSystem.Models;

namespace ProductionManagementSystem.ViewModels;

public class OrderFormViewModel
{
    public int Id { get; set; }

    [Required]
    [Display(Name = "Продукт")]
    public int ProductId { get; set; }

    [Required]
    [Range(1, 100000)]
    [Display(Name = "Количество")]
    public int Quantity { get; set; } = 1;

    [Required(ErrorMessage = "Выберите производственную линию")]
    [Range(1, int.MaxValue, ErrorMessage = "Выберите производственную линию")]
    [Display(Name = "Производственная линия")]
    public int ProductionLineId { get; set; }

    [Display(Name = "Дата начала")]
    public DateTime StartDate { get; set; } = DateTime.Now;

    public int ProductionTimePerUnit { get; set; }
    public string? ProductName { get; set; }
    public DateTime? EstimatedEndDate { get; set; }
    public string? MaterialsCheckMessage { get; set; }
}

public class OrderListItemViewModel
{
    public int Id { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime EstimatedEndDate { get; set; }
    public int ProgressPercent { get; set; }
    public int? ProductionLineId { get; set; }
    public string? ProductionLineName { get; set; }
    public bool CanStart => Status == OrderStatus.Pending && ProductionLineId.HasValue;
}
