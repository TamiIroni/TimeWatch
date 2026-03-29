namespace TimeClock.API.Data.Entities;

public class AuditLog
{
    public int AuditId { get; set; }
    public string EntityType { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public int? PerformedByEmployeeId { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
    public string? IpAddress { get; set; }
    public string? Metadata { get; set; }
}
