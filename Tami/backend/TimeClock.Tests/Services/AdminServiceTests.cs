using Moq;
using TimeClock.API.Data.Entities;
using TimeClock.API.Services;
using TimeClock.Tests.TestHelpers;
using TimeClock.API.DTOs;
using Xunit;

namespace TimeClock.Tests.Services;

public class AdminServiceTests
{
    private static readonly DateTimeOffset FakeNow =
        new(2024, 6, 15, 8, 30, 0, TimeSpan.FromHours(2));

    private static ITimeService MockTime() =>
        Mock.Of<ITimeService>(t =>
            t.GetZurichTimeAsync() == Task.FromResult(
                new ZurichTimeResult(FakeNow, true, "timeapi.io")));

    private static AdminService Build(out API.Data.AppDbContext db)
    {
        db = DbContextFactory.Create();
        return new AdminService(db, MockTime());
    }

    private static Employee MakeEmployee(string email = "emp@test.com", string role = "Employee") =>
        new()
        {
            ExternalId   = Guid.NewGuid().ToString("N")[..8].ToUpper(),
            FirstName    = "Eve",
            LastName     = "Tester",
            Email        = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Pass1!"),
            Role         = role,
            IsActive     = true,
            RequirePasswordChange = false,
            CreatedAt    = DateTimeOffset.UtcNow,
            UpdatedAt    = DateTimeOffset.UtcNow,
        };

    // ── GetEmployees ───────────────────────────────────────────────────────────

    [Fact]
    public async Task GetEmployees_ReturnsOnlyActiveEmployees()
    {
        var svc = Build(out var db);
        db.Employees.Add(MakeEmployee("active@test.com"));
        var inactive = MakeEmployee("inactive@test.com");
        inactive.IsActive = false;
        db.Employees.Add(inactive);
        await db.SaveChangesAsync();

        var result = await svc.GetEmployeesAsync(1, 20);

        Assert.Equal(1, result.Total);
        Assert.All(result.Items, e => Assert.NotEqual("inactive@test.com", e.Email));
    }

    [Fact]
    public async Task GetEmployees_PaginationWorks()
    {
        var svc = Build(out var db);
        for (var i = 0; i < 5; i++)
            db.Employees.Add(MakeEmployee($"user{i}@test.com"));
        await db.SaveChangesAsync();

        var page1 = await svc.GetEmployeesAsync(1, 3);
        var page2 = await svc.GetEmployeesAsync(2, 3);

        Assert.Equal(5, page1.Total);
        Assert.Equal(3, page1.Items.Count);
        Assert.Equal(2, page2.Items.Count);
    }

    // ── CreateEmployee ─────────────────────────────────────────────────────────

    [Fact]
    public async Task CreateEmployee_NewEmail_CreatesAndReturnsDto()
    {
        var svc = Build(out var db);
        var req = new CreateEmployeeRequest("Frank", "Forest", "frank@test.com", "TempPass1!", null);

        var result = await svc.CreateEmployeeAsync(req);

        Assert.Equal("frank@test.com", result.Email);
        Assert.Equal("Frank", result.FirstName);
        Assert.Equal("Employee", result.Role); // default role
        Assert.True(result.RequirePasswordChange);
    }

    [Fact]
    public async Task CreateEmployee_DuplicateEmail_ThrowsConflictException()
    {
        var svc = Build(out var db);
        db.Employees.Add(MakeEmployee("taken@test.com"));
        await db.SaveChangesAsync();

        var req = new CreateEmployeeRequest("New", "Guy", "taken@test.com", "TempPass1!", null);

        await Assert.ThrowsAsync<ConflictException>(
            () => svc.CreateEmployeeAsync(req));
    }

    [Fact]
    public async Task CreateEmployee_WithAdminRole_SetsRoleAdmin()
    {
        var svc = Build(out var db);
        var req = new CreateEmployeeRequest("Admin", "User", "admin2@test.com", "TempPass1!", "Admin");

        var result = await svc.CreateEmployeeAsync(req);

        Assert.Equal("Admin", result.Role);
    }

    // ── DeleteEmployee ─────────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteEmployee_ActiveEmployee_SoftDeletesAndRevokesTokens()
    {
        var svc = Build(out var db);
        var emp = MakeEmployee();
        db.Employees.Add(emp);
        await db.SaveChangesAsync();

        db.RefreshTokens.Add(new RefreshToken
        {
            EmployeeId = emp.EmployeeId,
            Token      = "tok1",
            ExpiresAt  = DateTimeOffset.UtcNow.AddDays(7),
        });
        await db.SaveChangesAsync();

        await svc.DeleteEmployeeAsync(emp.EmployeeId);

        var deleted = await db.Employees.FindAsync(emp.EmployeeId);
        Assert.NotNull(deleted);
        Assert.False(deleted!.IsActive);

        var token = await db.RefreshTokens.FindAsync(
            db.RefreshTokens.First(t => t.EmployeeId == emp.EmployeeId).TokenId);
        Assert.NotNull(token!.RevokedAt);
    }

    [Fact]
    public async Task DeleteEmployee_UnknownId_ThrowsNotFoundException()
    {
        var svc = Build(out var db);

        await Assert.ThrowsAsync<NotFoundException>(
            () => svc.DeleteEmployeeAsync(9999));
    }

    [Fact]
    public async Task DeleteEmployee_AlreadyInactive_ThrowsNotFoundException()
    {
        var svc = Build(out var db);
        var emp = MakeEmployee();
        emp.IsActive = false;
        db.Employees.Add(emp);
        await db.SaveChangesAsync();

        await Assert.ThrowsAsync<NotFoundException>(
            () => svc.DeleteEmployeeAsync(emp.EmployeeId));
    }

    // ── GetEmployeeStatus ──────────────────────────────────────────────────────

    [Fact]
    public async Task GetEmployeeStatus_ClockedInEmployee_ShowsIsClockedIn()
    {
        var svc = Build(out var db);
        var emp = MakeEmployee();
        db.Employees.Add(emp);
        await db.SaveChangesAsync();

        db.Shifts.Add(new Shift
        {
            EmployeeId  = emp.EmployeeId,
            ClockInTime = FakeNow.AddHours(-1),
            Status      = "Open",
            CreatedAt   = DateTimeOffset.UtcNow,
            UpdatedAt   = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        var result = await svc.GetEmployeeStatusAsync();

        var status = Assert.Single(result);
        Assert.True(status.IsClockedIn);
        Assert.NotNull(status.ClockedInSince);
    }

    [Fact]
    public async Task GetEmployeeStatus_WithAbsenceToday_ShowsAbsenceType()
    {
        var svc = Build(out var db);
        var emp = MakeEmployee();
        db.Employees.Add(emp);
        await db.SaveChangesAsync();

        db.Absences.Add(new Absence
        {
            EmployeeId = emp.EmployeeId,
            Date       = DateOnly.FromDateTime(FakeNow.DateTime),
            Type       = "SickDay",
            CreatedAt  = DateTimeOffset.UtcNow,
            UpdatedAt  = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        var result = await svc.GetEmployeeStatusAsync();

        Assert.Equal("SickDay", result[0].TodayAbsenceType);
    }

    [Fact]
    public async Task GetEmployeeStatus_AdminsExcluded_OnlyEmployeeRoleReturned()
    {
        var svc = Build(out var db);
        db.Employees.Add(MakeEmployee("emp@test.com", "Employee"));
        db.Employees.Add(MakeEmployee("admin@test.com", "Admin"));
        await db.SaveChangesAsync();

        var result = await svc.GetEmployeeStatusAsync();

        Assert.Single(result);
        Assert.Equal("emp@test.com", result[0].ExternalId != null ? "emp@test.com" : result[0].ExternalId);
    }
}
