namespace TimeClock.API.DTOs;

public record BreakDto(
    int BreakId,
    int ShiftId,
    DateTimeOffset StartTime,
    DateTimeOffset? EndTime,
    int? DurationMinutes
);
