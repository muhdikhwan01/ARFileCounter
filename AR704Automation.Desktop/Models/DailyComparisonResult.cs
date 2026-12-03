namespace AR704Automation.Desktop.Models;

public enum DailyRunStatus { Pending, Success, Mismatch, Failed }

public sealed class DailyComparisonResult
{
    public DateTime Date { get; init; }
    public string ProcessId { get; init; } = "AR704";
    public string AgencyId { get; init; } = "900015";
    public int? IPaymentCount { get; set; }
    public int? IGFMASCount { get; set; }
    public int? Difference => IPaymentCount.HasValue && IGFMASCount.HasValue
        ? IPaymentCount.Value - IGFMASCount.Value : null;
    public DailyRunStatus Status { get; set; } = DailyRunStatus.Pending;
    public string? ErrorMessage { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}
