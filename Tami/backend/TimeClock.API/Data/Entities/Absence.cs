namespace TimeClock.API.Data.Entities;

public class Absence
{
    public int AbsenceId { get; set; }
    public int EmployeeId { get; set; }
    public DateOnly Date { get; set; }
    public string Type { get; set; } = "DayOff"; // "DayOff" | "SickDay"
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public Employee Employee { get; set; } = null!;
}
