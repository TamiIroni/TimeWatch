namespace TimeClock.API.Data.Entities;

public class RefreshToken
{
    public int TokenId { get; set; }
    public int EmployeeId { get; set; }
    public string Token { get; set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }

    public Employee Employee { get; set; } = null!;
}
