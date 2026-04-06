using Moq;
using TimeClock.API.Data.Entities;
using TimeClock.API.Services;
using TimeClock.Tests.TestHelpers;
using Xunit;

namespace TimeClock.Tests.Services;

public class BreakServiceTests
{
    private static readonly DateTimeOffset FakeNow =
        new(2024, 6, 15, 12, 0, 0, TimeSpan.FromHours(2));

    private static ITimeService MockTime(DateTimeOffset? at = null) =>
        Mock.Of<ITimeService>(t =>
            t.GetZurichTimeAsync() == Task.FromResult(
                new ZurichTimeResult(at ?? FakeNow, true, "timeapi.io")));

    private static BreakService Build(out API.Data.AppDbContext db, ITimeService? time = null)
    {
        db = DbContextFactory.Create();
        return new BreakService(db, time ?? MockTime());
    }

    private static async Task<(Employee emp, Shift shift)> SeedOpenShift(API.Data.AppDbContext db)
    {
        var emp = new Employee
        {
            ExternalId   = "EXT00001",
            FirstName    = "Carol",
            LastName     = "Dev",
            Email        = "carol@test.com",
            PasswordHash = "hash",
            IsActive     = true,
            CreatedAt    = DateTimeOffset.UtcNow,
            UpdatedAt    = DateTimeOffset.UtcNow,
        };
        db.Employees.Add(emp);
        await db.SaveChangesAsync();

        var shift = new Shift
        {
            EmployeeId  = emp.EmployeeId,
            ClockInTime = FakeNow.AddHours(-2),
            Status      = "Open",
            CreatedAt   = DateTimeOffset.UtcNow,
            UpdatedAt   = DateTimeOffset.UtcNow,
        };
        db.Shifts.Add(shift);
        await db.SaveChangesAsync();

        return (emp, shift);
    }

    // ── StartBreak ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task StartBreak_WhenClockedIn_CreatesOpenBreak()
    {
        var svc = Build(out var db);
        var (emp, _) = await SeedOpenShift(db);

        var result = await svc.StartBreakAsync(emp.EmployeeId);

        Assert.Equal(FakeNow, result.StartTime);
        Assert.Null(result.EndTime);
    }

    [Fact]
    public async Task StartBreak_NotClockedIn_ThrowsNotClockedInConflict()
    {
        var svc = Build(out var db);
        var emp = new Employee
        {
            ExternalId = "EXT00002", FirstName = "No", LastName = "Shift",
            Email = "noshif@test.com", PasswordHash = "h", IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow, UpdatedAt = DateTimeOffset.UtcNow,
        };
        db.Employees.Add(emp);
        await db.SaveChangesAsync();

        var ex = await Assert.ThrowsAsync<ShiftConflictException>(
            () => svc.StartBreakAsync(emp.EmployeeId));
        Assert.Equal("NotClockedIn", ex.Code);
    }

    // ── EndBreak ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task EndBreak_WithActiveBreak_ClosesBreakAndCalculatesDuration()
    {
        var breakStart = FakeNow.AddMinutes(-30);
        var svc = Build(out var db, MockTime(FakeNow));
        var (emp, shift) = await SeedOpenShift(db);
        db.Breaks.Add(new Break
        {
            ShiftId   = shift.ShiftId,
            StartTime = breakStart,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        var result = await svc.EndBreakAsync(emp.EmployeeId);

        Assert.Equal(FakeNow, result.EndTime);
        Assert.Equal(30, result.DurationMinutes);
    }

    [Fact]
    public async Task EndBreak_NoActiveBreak_ThrowsNoActiveBreakConflict()
    {
        var svc = Build(out var db);
        var (emp, _) = await SeedOpenShift(db);

        var ex = await Assert.ThrowsAsync<ShiftConflictException>(
            () => svc.EndBreakAsync(emp.EmployeeId));
        Assert.Equal("NoActiveBreak", ex.Code);
    }

    [Fact]
    public async Task EndBreak_NotClockedIn_ThrowsNotClockedInConflict()
    {
        var svc = Build(out var db);
        var emp = new Employee
        {
            ExternalId = "EXT00003", FirstName = "X", LastName = "X",
            Email = "x@test.com", PasswordHash = "h", IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow, UpdatedAt = DateTimeOffset.UtcNow,
        };
        db.Employees.Add(emp);
        await db.SaveChangesAsync();

        var ex = await Assert.ThrowsAsync<ShiftConflictException>(
            () => svc.EndBreakAsync(emp.EmployeeId));
        Assert.Equal("NotClockedIn", ex.Code);
    }

    // ── GetCurrentBreak ────────────────────────────────────────────────────────

    [Fact]
    public async Task GetCurrentBreak_ActiveBreakExists_ReturnsBreak()
    {
        var svc = Build(out var db);
        var (emp, shift) = await SeedOpenShift(db);
        db.Breaks.Add(new Break
        {
            ShiftId   = shift.ShiftId,
            StartTime = FakeNow.AddMinutes(-10),
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        var result = await svc.GetCurrentBreakAsync(emp.EmployeeId);

        Assert.NotNull(result);
        Assert.Null(result.EndTime);
    }

    [Fact]
    public async Task GetCurrentBreak_NoActiveBreak_ReturnsNull()
    {
        var svc = Build(out var db);
        var (emp, _) = await SeedOpenShift(db);

        var result = await svc.GetCurrentBreakAsync(emp.EmployeeId);

        Assert.Null(result);
    }

    [Fact]
    public async Task GetCurrentBreak_NotClockedIn_ReturnsNull()
    {
        var svc = Build(out var db);
        var emp = new Employee
        {
            ExternalId = "EXT00004", FirstName = "Y", LastName = "Y",
            Email = "y@test.com", PasswordHash = "h", IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow, UpdatedAt = DateTimeOffset.UtcNow,
        };
        db.Employees.Add(emp);
        await db.SaveChangesAsync();

        var result = await svc.GetCurrentBreakAsync(emp.EmployeeId);

        Assert.Null(result);
    }
}
