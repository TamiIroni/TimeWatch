namespace TimeClock.API.Data.Entities;

public class Shift
{
    public int ShiftId { get; set; }
    public int EmployeeId { get; set; }
    public DateTimeOffset ClockInTime { get; set; }
    public DateTimeOffset? ClockOutTime { get; set; }
    public int? DurationMinutes { get; set; }
    public string Status { get; set; } = "Open";
    public string? ForcedCloseReason { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public Employee Employee { get; set; } = null!;
    public ICollection<Break> Breaks { get; set; } = [];
}
