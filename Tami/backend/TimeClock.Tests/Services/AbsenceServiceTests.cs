using Moq;
using TimeClock.API.Data.Entities;
using TimeClock.API.Services;
using TimeClock.Tests.TestHelpers;
using Xunit;

namespace TimeClock.Tests.Services;

public class AbsenceServiceTests
{
    private static readonly DateTimeOffset FakeNow =
        new(2024, 6, 15, 9, 0, 0, TimeSpan.FromHours(2));

    private static DateOnly Today => DateOnly.FromDateTime(FakeNow.DateTime);

    private static ITimeService MockTime() =>
        Mock.Of<ITimeService>(t =>
            t.GetZurichTimeAsync() == Task.FromResult(
                new ZurichTimeResult(FakeNow, true, "timeapi.io")));

    private static AbsenceService Build(out API.Data.AppDbContext db)
    {
        db = DbContextFactory.Create();
        return new AbsenceService(db, MockTime());
    }

    private static async Task<Employee> SeedEmployee(API.Data.AppDbContext db)
    {
        var emp = new Employee
        {
            ExternalId   = "EXT00001",
            FirstName    = "Dan",
            LastName     = "Dev",
            Email        = "dan@test.com",
            PasswordHash = "hash",
            IsActive     = true,
            CreatedAt    = DateTimeOffset.UtcNow,
            UpdatedAt    = DateTimeOffset.UtcNow,
        };
        db.Employees.Add(emp);
        await db.SaveChangesAsync();
        return emp;
    }

    // ── GetTodayAbsence ────────────────────────────────────────────────────────

    [Fact]
    public async Task GetTodayAbsence_AbsenceExists_ReturnsDto()
    {
        var svc = Build(out var db);
        var emp = await SeedEmployee(db);
        db.Absences.Add(new Absence
        {
            EmployeeId = emp.EmployeeId,
            Date       = Today,
            Type       = "SickDay",
            CreatedAt  = DateTimeOffset.UtcNow,
            UpdatedAt  = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        var result = await svc.GetTodayAbsenceAsync(emp.EmployeeId);

        Assert.NotNull(result);
        Assert.Equal("SickDay", result.Type);
        Assert.Equal(Today, result.Date);
    }

    [Fact]
    public async Task GetTodayAbsence_NoAbsence_ReturnsNull()
    {
        var svc = Build(out var db);
        var emp = await SeedEmployee(db);

        var result = await svc.GetTodayAbsenceAsync(emp.EmployeeId);

        Assert.Null(result);
    }

    // ── SetTodayAbsence ────────────────────────────────────────────────────────

    [Fact]
    public async Task SetTodayAbsence_NoExisting_CreatesAbsence()
    {
        var svc = Build(out var db);
        var emp = await SeedEmployee(db);

        var result = await svc.SetTodayAbsenceAsync(emp.EmployeeId, "DayOff");

        Assert.Equal("DayOff", result.Type);
        Assert.Equal(Today, result.Date);
        Assert.Equal(emp.EmployeeId, result.EmployeeId);
    }

    [Fact]
    public async Task SetTodayAbsence_ExistingAbsence_UpdatesType()
    {
        var svc = Build(out var db);
        var emp = await SeedEmployee(db);
        db.Absences.Add(new Absence
        {
            EmployeeId = emp.EmployeeId,
            Date       = Today,
            Type       = "DayOff",
            CreatedAt  = DateTimeOffset.UtcNow,
            UpdatedAt  = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        var result = await svc.SetTodayAbsenceAsync(emp.EmployeeId, "SickDay");

        Assert.Equal("SickDay", result.Type);
        var count = db.Absences.Count(a => a.EmployeeId == emp.EmployeeId && a.Date == Today);
        Assert.Equal(1, count); // no duplicate
    }

    // ── DeleteTodayAbsence ─────────────────────────────────────────────────────

    [Fact]
    public async Task DeleteTodayAbsence_AbsenceExists_RemovesIt()
    {
        var svc = Build(out var db);
        var emp = await SeedEmployee(db);
        db.Absences.Add(new Absence
        {
            EmployeeId = emp.EmployeeId,
            Date       = Today,
            Type       = "DayOff",
            CreatedAt  = DateTimeOffset.UtcNow,
            UpdatedAt  = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        await svc.DeleteTodayAbsenceAsync(emp.EmployeeId);

        Assert.False(db.Absences.Any(a => a.EmployeeId == emp.EmployeeId && a.Date == Today));
    }

    [Fact]
    public async Task DeleteTodayAbsence_NoAbsence_ThrowsNotFoundException()
    {
        var svc = Build(out var db);
        var emp = await SeedEmployee(db);

        await Assert.ThrowsAsync<NotFoundException>(
            () => svc.DeleteTodayAbsenceAsync(emp.EmployeeId));
    }

    // ── GetHistory ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetHistory_ReturnsPagedAbsencesDescending()
    {
        var svc = Build(out var db);
        var emp = await SeedEmployee(db);
        for (var i = 1; i <= 5; i++)
            db.Absences.Add(new Absence
            {
                EmployeeId = emp.EmployeeId,
                Date       = Today.AddDays(-i),
                Type       = "DayOff",
                CreatedAt  = DateTimeOffset.UtcNow,
                UpdatedAt  = DateTimeOffset.UtcNow,
            });
        await db.SaveChangesAsync();

        var result = await svc.GetHistoryAsync(emp.EmployeeId, page: 1, pageSize: 3);

        Assert.Equal(5, result.Total);
        Assert.Equal(3, result.Items.Count);
        // Should be ordered descending by date
        Assert.True(result.Items[0].Date > result.Items[1].Date);
    }

    [Fact]
    public async Task GetHistory_EmptyHistory_ReturnsEmptyPage()
    {
        var svc = Build(out var db);
        var emp = await SeedEmployee(db);

        var result = await svc.GetHistoryAsync(emp.EmployeeId, page: 1, pageSize: 20);

        Assert.Equal(0, result.Total);
        Assert.Empty(result.Items);
    }
}
