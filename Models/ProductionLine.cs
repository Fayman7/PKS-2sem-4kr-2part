using System.ComponentModel.DataAnnotations;

namespace ProductionManagementSystem.Models;

public class ProductionLine
{
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Active или Stopped.</summary>
    [Required]
    [StringLength(20)]
    public string Status { get; set; } = LineStatus.Active;

    [Range(0.5, 2.0, ErrorMessage = "Коэффициент эффективности от 0,5 до 2,0")]
    public float EfficiencyFactor { get; set; } = 1f;

    public int? CurrentWorkOrderId { get; set; }
    public WorkOrder? CurrentWorkOrder { get; set; }

    public ICollection<WorkOrder> WorkOrders { get; set; } = new List<WorkOrder>();
}

public static class LineStatus
{
    public const string Active = "Active";
    public const string Stopped = "Stopped";
}
