using System.ComponentModel.DataAnnotations;

namespace ProductionManagementSystem.Models;

public class WorkOrder
{
    public int Id { get; set; }

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public int? ProductionLineId { get; set; }
    public ProductionLine? ProductionLine { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }

    public DateTime StartDate { get; set; }
    public DateTime EstimatedEndDate { get; set; }

    [Required]
    [StringLength(20)]
    public string Status { get; set; } = OrderStatus.Pending;

    /// <summary>Прогресс выполнения 1–100.</summary>
    [Range(1, 100, ErrorMessage = "Прогресс — целое число от 1 до 100")]
    public int ProgressPercent { get; set; } = 1;

    /// <summary>Общая длительность производства (мин).</summary>
    public double TotalProductionMinutes { get; set; }

    /// <summary>Уже «отработанные» минуты на момент паузы.</summary>
    public double CompletedMinutesBeforePause { get; set; }

    /// <summary>Когда производство приостановлено (остановка линии).</summary>
    public DateTime? ProductionPausedAt { get; set; }

    /// <summary>Когда производство возобновлено после паузы.</summary>
    public DateTime? LastResumeAt { get; set; }
}

public static class OrderStatus
{
    public const string Pending = "Pending";
    public const string InProgress = "InProgress";
    public const string Completed = "Completed";
    public const string Cancelled = "Cancelled";

    public static readonly string[] ActiveStatuses = [Pending, InProgress];
}
