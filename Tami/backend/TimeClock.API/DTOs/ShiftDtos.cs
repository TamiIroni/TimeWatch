namespace TimeClock.API.DTOs;

public record ShiftDto(
    int ShiftId,
    int EmployeeId,
    string? EmployeeName,
    DateTimeOffset ClockInTime,
    DateTimeOffset? ClockOutTime,
    int? DurationMinutes,
    string Status,
    string? ForcedCloseReason,
    int TotalBreakMinutes
);

public record ShiftSummaryDto(
    string Period,
    int TotalMinutes,
    int ShiftsCount,
    int AverageMinutes
);

public record ForceCloseRequest(string Reason);

public record PagedResult<T>(
    List<T> Items,
    int Total,
    int Page,
    int PageSize
);
