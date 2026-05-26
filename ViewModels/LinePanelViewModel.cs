using System.ComponentModel.DataAnnotations;

namespace ProductionManagementSystem.ViewModels;

public class LinePanelViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;

    [Range(0.5, 2.0)]
    public float EfficiencyFactor { get; set; } = 1f;

    public string? CurrentProductName { get; set; }
    public int? CurrentOrderId { get; set; }

    [Range(1, 100)]
    public int ProgressPercent { get; set; } = 1;

    public List<LineScheduleItem> Schedule { get; set; } = new();
}

public class LineScheduleItem
{
    public int OrderId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EstimatedEndDate { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class LineEfficiencyViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    [Range(0.5, 2.0, ErrorMessage = "Коэффициент эффективности от 0,5 до 2,0")]
    public float EfficiencyFactor { get; set; } = 1f;
}

public class StartLineViewModel
{
    public int LineId { get; set; }

    [Display(Name = "Заказ")]
    public int WorkOrderId { get; set; }
}

public class RescheduleViewModel
{
    public int OrderId { get; set; }
    public int LineId { get; set; }
    public DateTime NewStartDate { get; set; } = DateTime.Now;
}

public class PendingOrderOption
{
    public int Id { get; set; }
    public string Display { get; set; } = string.Empty;
    public int? ProductionLineId { get; set; }
}
