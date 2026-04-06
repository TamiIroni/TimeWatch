namespace TimeClock.API.DTOs;

public record EmployeeStatusDto(
    int EmployeeId,
    string ExternalId,
    string FirstName,
    string LastName,
    bool IsClockedIn,
    DateTimeOffset? ClockedInSince,
    int? OpenShiftId,
    string? TodayAbsenceType
);

public record CreateEmployeeRequest(
    string FirstName,
    string LastName,
    string Email,
    string TemporaryPassword,
    string? Role
);
