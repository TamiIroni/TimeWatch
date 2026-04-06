using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Moq;
using TimeClock.API.Data.Entities;
using TimeClock.API.Helpers;
using TimeClock.API.Services;
using TimeClock.Tests.TestHelpers;
using Xunit;

namespace TimeClock.Tests.Services;

public class AuthServiceTests
{
    // ── Helpers ────────────────────────────────────────────────────────────────

    private static JwtHelper BuildJwtHelper() =>
        new(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Secret"]   = "super-secret-key-for-testing-at-least-32-chars!",
                ["Jwt:Issuer"]   = "test-issuer",
                ["Jwt:Audience"] = "test-audience"
            })
            .Build());

    private static AuthService Build(out API.Data.AppDbContext db, IEmailService? email = null)
    {
        db = DbContextFactory.Create();
        return new AuthService(db, BuildJwtHelper(), email ?? Mock.Of<IEmailService>());
    }

    private static Employee ActiveEmployee(string email = "alice@test.com", string password = "Pa$$w0rd") =>
        new()
        {
            EmployeeId    = 0, // EF assigns in InMemory
            ExternalId    = "EXT00001",
            FirstName     = "Alice",
            LastName      = "Smith",
            Email         = email,
            PasswordHash  = BCrypt.Net.BCrypt.HashPassword(password),
            Role          = "Employee",
            IsActive      = true,
            RequirePasswordChange = false,
            CreatedAt     = DateTimeOffset.UtcNow,
            UpdatedAt     = DateTimeOffset.UtcNow,
        };

    // ── Login ──────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Login_ValidCredentials_ReturnsTokensAndEmployee()
    {
        var svc = Build(out var db);
        db.Employees.Add(ActiveEmployee());
        await db.SaveChangesAsync();

        var result = await svc.LoginAsync("alice@test.com", "Pa$$w0rd");

        Assert.NotEmpty(result.AccessToken);
        Assert.NotEmpty(result.RefreshToken);
        Assert.Equal("alice@test.com", result.Employee.Email);
    }

    [Fact]
    public async Task Login_ValidCredentials_PersistsRefreshToken()
    {
        var svc = Build(out var db);
        db.Employees.Add(ActiveEmployee());
        await db.SaveChangesAsync();

        var result = await svc.LoginAsync("alice@test.com", "Pa$$w0rd");

        var stored = await db.RefreshTokens.SingleAsync(t => t.Token == result.RefreshToken);
        Assert.Null(stored.RevokedAt);
        Assert.True(stored.ExpiresAt > DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task Login_WrongPassword_ThrowsUnauthorized()
    {
        var svc = Build(out var db);
        db.Employees.Add(ActiveEmployee());
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<UnauthorizedException>(
            () => svc.LoginAsync("alice@test.com", "wrong"));
    }

    [Fact]
    public async Task Login_UnknownEmail_ThrowsUnauthorized()
    {
        var svc = Build(out var db);

        await Assert.ThrowsAsync<UnauthorizedException>(
            () => svc.LoginAsync("nobody@test.com", "Pa$$w0rd"));
    }

    [Fact]
    public async Task Login_InactiveEmployee_ThrowsUnauthorized()
    {
        var svc = Build(out var db);
        var emp = ActiveEmployee();
        emp.IsActive = false;
        db.Employees.Add(emp);
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<UnauthorizedException>(
            () => svc.LoginAsync("alice@test.com", "Pa$$w0rd"));
    }

    // ── Refresh ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Refresh_ValidToken_ReturnsNewTokensAndRevokesOld()
    {
        var svc = Build(out var db);
        var emp = ActiveEmployee();
        db.Employees.Add(emp);
        await db.SaveChangesAsync();

        db.RefreshTokens.Add(new RefreshToken
        {
            EmployeeId = emp.EmployeeId,
            Token      = "valid-token",
            ExpiresAt  = DateTimeOffset.UtcNow.AddDays(7),
        });
        await db.SaveChangesAsync();

        var result = await svc.RefreshAsync("valid-token");

        Assert.NotEmpty(result.AccessToken);
        Assert.NotEqual("valid-token", result.RefreshToken); // rotated

        var old = await db.RefreshTokens.SingleAsync(t => t.Token == "valid-token");
        Assert.NotNull(old.RevokedAt);
    }

    [Fact]
    public async Task Refresh_ExpiredToken_ThrowsUnauthorized()
    {
        var svc = Build(out var db);
        var emp = ActiveEmployee();
        db.Employees.Add(emp);
        db.RefreshTokens.Add(new RefreshToken
        {
            EmployeeId = emp.EmployeeId,
            Token      = "old-token",
            ExpiresAt  = DateTimeOffset.UtcNow.AddDays(-1),
        });
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<UnauthorizedException>(() => svc.RefreshAsync("old-token"));
    }

    [Fact]
    public async Task Refresh_RevokedToken_ThrowsUnauthorized()
    {
        var svc = Build(out var db);
        var emp = ActiveEmployee();
        db.Employees.Add(emp);
        db.RefreshTokens.Add(new RefreshToken
        {
            EmployeeId = emp.EmployeeId,
            Token      = "revoked-token",
            ExpiresAt  = DateTimeOffset.UtcNow.AddDays(7),
            RevokedAt  = DateTimeOffset.UtcNow.AddMinutes(-5),
        });
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<UnauthorizedException>(() => svc.RefreshAsync("revoked-token"));
    }

    [Fact]
    public async Task Refresh_UnknownToken_ThrowsUnauthorized()
    {
        var svc = Build(out var db);

        await Assert.ThrowsAsync<UnauthorizedException>(() => svc.RefreshAsync("ghost-token"));
    }

    // ── Logout ─────────────────────────────────────────────────────────────────

    [Fact]
    public async Task Logout_ActiveToken_RevokesToken()
    {
        var svc = Build(out var db);
        var emp = ActiveEmployee();
        db.Employees.Add(emp);
        db.RefreshTokens.Add(new RefreshToken
        {
            EmployeeId = emp.EmployeeId,
            Token      = "live-token",
            ExpiresAt  = DateTimeOffset.UtcNow.AddDays(7),
        });
        await db.SaveChangesAsync();

        await svc.LogoutAsync("live-token");

        var token = await db.RefreshTokens.SingleAsync(t => t.Token == "live-token");
        Assert.NotNull(token.RevokedAt);
    }

    [Fact]
    public async Task Logout_UnknownToken_DoesNotThrow()
    {
        var svc = Build(out var db);

        var ex = await Record.ExceptionAsync(() => svc.LogoutAsync("ghost"));
        Assert.Null(ex);
    }

    // ── ForgotPassword ─────────────────────────────────────────────────────────

    [Fact]
    public async Task ForgotPassword_KnownEmail_SetsHashedResetCodeAndSendsEmail()
    {
        var emailMock = new Mock<IEmailService>();
        var svc = Build(out var db, emailMock.Object);
        db.Employees.Add(ActiveEmployee());
        await db.SaveChangesAsync();

        await svc.ForgotPasswordAsync("alice@test.com");

        var emp = await db.Employees.SingleAsync();
        Assert.NotNull(emp.PasswordResetCode);
        Assert.True(emp.PasswordResetCodeExpiry > DateTimeOffset.UtcNow);
        emailMock.Verify(
            e => e.SendPasswordResetCodeAsync("alice@test.com", "Alice", It.IsAny<string>()),
            Times.Once);
    }

    [Fact]
    public async Task ForgotPassword_UnknownEmail_SilentAndNoEmail()
    {
        var emailMock = new Mock<IEmailService>();
        var svc = Build(out var db, emailMock.Object);

        var ex = await Record.ExceptionAsync(() => svc.ForgotPasswordAsync("ghost@test.com"));
        Assert.Null(ex);
        emailMock.Verify(
            e => e.SendPasswordResetCodeAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);
    }

    // ── ResetPassword ──────────────────────────────────────────────────────────

    [Fact]
    public async Task ResetPassword_ValidCode_UpdatesHashAndClearsCode()
    {
        const string code = "654321";
        var svc = Build(out var db);
        var emp = ActiveEmployee();
        emp.PasswordResetCode   = BCrypt.Net.BCrypt.HashPassword(code);
        emp.PasswordResetCodeExpiry = DateTimeOffset.UtcNow.AddMinutes(15);
        emp.RequirePasswordChange = true;
        db.Employees.Add(emp);
        await db.SaveChangesAsync();

        await svc.ResetPasswordAsync("alice@test.com", code, "NewPass1!");

        var updated = await db.Employees.SingleAsync();
        Assert.True(BCrypt.Net.BCrypt.Verify("NewPass1!", updated.PasswordHash));
        Assert.Null(updated.PasswordResetCode);
        Assert.Null(updated.PasswordResetCodeExpiry);
        Assert.False(updated.RequirePasswordChange);
    }

    [Fact]
    public async Task ResetPassword_WrongCode_ThrowsUnauthorized()
    {
        var svc = Build(out var db);
        var emp = ActiveEmployee();
        emp.PasswordResetCode       = BCrypt.Net.BCrypt.HashPassword("111111");
        emp.PasswordResetCodeExpiry = DateTimeOffset.UtcNow.AddMinutes(15);
        db.Employees.Add(emp);
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<UnauthorizedException>(
            () => svc.ResetPasswordAsync("alice@test.com", "999999", "NewPass1!"));
    }

    [Fact]
    public async Task ResetPassword_ExpiredCode_ThrowsUnauthorized()
    {
        const string code = "123456";
        var svc = Build(out var db);
        var emp = ActiveEmployee();
        emp.PasswordResetCode       = BCrypt.Net.BCrypt.HashPassword(code);
        emp.PasswordResetCodeExpiry = DateTimeOffset.UtcNow.AddMinutes(-1); // expired
        db.Employees.Add(emp);
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<UnauthorizedException>(
            () => svc.ResetPasswordAsync("alice@test.com", code, "NewPass1!"));
    }
}
