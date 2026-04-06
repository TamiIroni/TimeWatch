namespace TimeClock.API.DTOs;

public record AbsenceDto(
    int AbsenceId,
    int EmployeeId,
    DateOnly Date,
    string Type,
    DateTimeOffset CreatedAt
);
