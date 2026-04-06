namespace TimeClock.API.Data.Entities;

public class Employee
{
    public int EmployeeId { get; set; }
    public string ExternalId { get; set; } = Guid.NewGuid().ToString("N")[..8].ToUpper();
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = "Employee";
    public bool IsActive { get; set; } = true;
    public bool RequirePasswordChange { get; set; } = true;
    public string? PasswordResetCode { get; set; }
    public DateTimeOffset? PasswordResetCodeExpiry { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public ICollection<Shift> Shifts { get; set; } = new List<Shift>();
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
}
