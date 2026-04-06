namespace TimeClock.API.Data.Entities;

public class Break
{
    public int BreakId { get; set; }
    public int ShiftId { get; set; }
    public DateTimeOffset StartTime { get; set; }
    public DateTimeOffset? EndTime { get; set; }
    public int? DurationMinutes { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public Shift Shift { get; set; } = null!;
}
