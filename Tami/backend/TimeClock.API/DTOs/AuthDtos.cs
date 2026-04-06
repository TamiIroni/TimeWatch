namespace TimeClock.API.DTOs;

public record LoginRequest(string Email, string Password);
public record ChangePasswordRequest(string CurrentPassword, string NewPassword);
public record ForgotPasswordRequest(string Email);
public record ResetPasswordRequest(string Email, string Code, string NewPassword);

public record AuthResult(string AccessToken, string RefreshToken, EmployeeDto Employee);

public record EmployeeDto(
    int EmployeeId,
    string ExternalId,
    string FirstName,
    string LastName,
    string Email,
    string Role,
    bool RequirePasswordChange
);
