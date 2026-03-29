using Microsoft.EntityFrameworkCore;
using TimeClock.API.Data;
using TimeClock.API.Data.Entities;
using TimeClock.API.DTOs;
using TimeClock.API.Helpers;

namespace TimeClock.API.Services;

public interface IAuthService
{
    Task<AuthResult> LoginAsync(string email, string password);
    Task<AuthResult> RefreshAsync(string refreshToken);
    Task LogoutAsync(string refreshToken);
}

public class AuthService : IAuthService
{
    private readonly AppDbContext _db;
    private readonly JwtHelper _jwt;

    public AuthService(AppDbContext db, JwtHelper jwt)
    {
        _db = db;
        _jwt = jwt;
    }

    public async Task<AuthResult> LoginAsync(string email, string password)
    {
        var employee = await _db.Employees
            .FirstOrDefaultAsync(e => e.Email == email && e.IsActive);

        if (employee == null || !BCrypt.Net.BCrypt.Verify(password, employee.PasswordHash))
            throw new UnauthorizedException("Invalid email or password.");

        return await CreateAuthResult(employee);
    }

    public async Task<AuthResult> RefreshAsync(string refreshToken)
    {
        var token = await _db.RefreshTokens
            .Include(t => t.Employee)
            .FirstOrDefaultAsync(t => t.Token == refreshToken && t.RevokedAt == null);

        if (token == null || token.ExpiresAt < DateTimeOffset.UtcNow)
            throw new UnauthorizedException("Invalid or expired refresh token.");

        // Rotate token
        token.RevokedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync();

        return await CreateAuthResult(token.Employee);
    }

    public async Task LogoutAsync(string refreshToken)
    {
        var token = await _db.RefreshTokens
            .FirstOrDefaultAsync(t => t.Token == refreshToken && t.RevokedAt == null);

        if (token != null)
        {
            token.RevokedAt = DateTimeOffset.UtcNow;
            await _db.SaveChangesAsync();
        }
    }

    private async Task<AuthResult> CreateAuthResult(Employee employee)
    {
        var accessToken = _jwt.GenerateAccessToken(employee);
        var refreshTokenStr = _jwt.GenerateRefreshToken();

        _db.RefreshTokens.Add(new RefreshToken
        {
            EmployeeId = employee.EmployeeId,
            Token = refreshTokenStr,
            ExpiresAt = DateTimeOffset.UtcNow.AddDays(7),
        });
        await _db.SaveChangesAsync();

        return new AuthResult(
            accessToken,
            refreshTokenStr,
            new EmployeeDto(
                employee.EmployeeId,
                employee.ExternalId,
                employee.FirstName,
                employee.LastName,
                employee.Email,
                employee.Role,
                employee.RequirePasswordChange
            )
        );
    }
}

public class UnauthorizedException : Exception
{
    public UnauthorizedException(string message) : base(message) { }
}
