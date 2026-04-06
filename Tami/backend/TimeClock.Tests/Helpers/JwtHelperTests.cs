using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using TimeClock.API.Data.Entities;
using TimeClock.API.Helpers;
using Xunit;

namespace TimeClock.Tests.Helpers;

public class JwtHelperTests
{
    private const string Secret   = "super-secret-jwt-key-at-least-32-chars-long!!";
    private const string Issuer   = "test-issuer";
    private const string Audience = "test-audience";

    private static JwtHelper Build() =>
        new(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Secret"]   = Secret,
                ["Jwt:Issuer"]   = Issuer,
                ["Jwt:Audience"] = Audience,
            })
            .Build());

    private static Employee SampleEmployee() => new()
    {
        EmployeeId            = 42,
        ExternalId            = "ABCD1234",
        FirstName             = "Grace",
        LastName              = "Hopper",
        Email                 = "grace@test.com",
        PasswordHash          = "hash",
        Role                  = "Admin",
        RequirePasswordChange = true,
        CreatedAt             = DateTimeOffset.UtcNow,
        UpdatedAt             = DateTimeOffset.UtcNow,
    };

    // ── GenerateAccessToken ────────────────────────────────────────────────────

    [Fact]
    public void GenerateAccessToken_ReturnsValidJwt()
    {
        var helper = Build();
        var token  = helper.GenerateAccessToken(SampleEmployee());

        Assert.NotEmpty(token);
        var handler = new JwtSecurityTokenHandler();
        Assert.True(handler.CanReadToken(token));
    }

    [Fact]
    public void GenerateAccessToken_ContainsExpectedClaims()
    {
        var helper    = Build();
        var employee  = SampleEmployee();
        var tokenStr  = helper.GenerateAccessToken(employee);

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Secret));
        var principal = new JwtSecurityTokenHandler().ValidateToken(tokenStr,
            new TokenValidationParameters
            {
                ValidateIssuer           = true,
                ValidIssuer              = Issuer,
                ValidateAudience         = true,
                ValidAudience            = Audience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey         = key,
                ClockSkew                = TimeSpan.Zero,
            }, out _);

        Assert.Equal("42", principal.FindFirstValue(ClaimTypes.NameIdentifier));
        Assert.Equal("grace@test.com", principal.FindFirstValue(ClaimTypes.Email));
        Assert.Equal("Admin", principal.FindFirstValue(ClaimTypes.Role));
        Assert.Equal("true", principal.FindFirstValue("requirePasswordChange"));
    }

    [Fact]
    public void GenerateAccessToken_ExpiresInApproximately15Minutes()
    {
        var helper   = Build();
        var tokenStr = helper.GenerateAccessToken(SampleEmployee());

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(tokenStr);

        var ttl = jwt.ValidTo.ToUniversalTime() - DateTime.UtcNow;
        Assert.True(ttl > TimeSpan.FromMinutes(14));
        Assert.True(ttl < TimeSpan.FromMinutes(16));
    }

    // ── GenerateRefreshToken ───────────────────────────────────────────────────

    [Fact]
    public void GenerateRefreshToken_ReturnsBase64String()
    {
        var helper = Build();
        var token  = helper.GenerateRefreshToken();

        Assert.NotEmpty(token);
        var bytes = Convert.FromBase64String(token); // throws if not valid base64
        Assert.Equal(64, bytes.Length);              // 64 random bytes
    }

    [Fact]
    public void GenerateRefreshToken_EachCallProducesUniqueToken()
    {
        var helper = Build();

        var t1 = helper.GenerateRefreshToken();
        var t2 = helper.GenerateRefreshToken();

        Assert.NotEqual(t1, t2);
    }
}
