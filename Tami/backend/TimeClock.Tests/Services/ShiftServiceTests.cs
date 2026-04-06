using Microsoft.EntityFrameworkCore;
using Moq;
using TimeClock.API.Data.Entities;
using TimeClock.API.Services;
using TimeClock.Tests.TestHelpers;
using Xunit;

namespace TimeClock.Tests.Services;

public class ShiftServiceTests
{
    // ── Helpers ────────────────────────────────────────────────────────────────

    private static readonly DateTimeOffset FakeNow =
        new(2024, 6, 15, 10, 0, 0, TimeSpan.FromHours(2));

    private static ITimeService MockTime(DateTimeOffset? at = null) =>
        Mock.Of<ITimeService>(t =>
            t.GetZurichTimeAsync() == Task.FromResult(
                new ZurichTimeResult(at ?? FakeNow, true, "timeapi.io")));

    private static ShiftService Build(out API.Data.AppDbContext db, ITimeService? time = null)
    {
        db = DbContextFactory.Create();
        return new ShiftService(db, time ?? MockTime());
    }

    private static Employee SeedEmployee(API.Data.AppDbContext db, int id = 1) =>
        SeedEmployeeAsync(db, id).GetAwaiter().GetResult();

    private static async Task<Employee> SeedEmployeeAsync(API.Data.AppDbContext db, int id = 1)
    {
        var emp = new Employee
        {
            ExternalId   = $"EXT{id:D5}",
            FirstName    = "Bob",
            LastName     = "Builder",
            Email        = $"bob{id}@test.com",
            PasswordHash = "hash",
            IsActive     = true,
            CreatedAt    = DateTimeOffset.UtcNow,
            UpdatedAt    = DateTimeOffset.UtcNow,
        };
        db.Employees.Add(emp);
        await db.SaveChangesAsync();
        return emp;
    }

    // ── ClockIn ────────────────────────────────────────────────────────────────

    [Fact]
    public async Task ClockIn_NoPreviousShift_CreatesOpenShift()
    {
        var svc = Build(out var db);
        var emp = SeedEmployee(db);

        var result = await svc.ClockInAsync(emp.EmployeeId);

        Assert.Equal("Open", result.Status);
        Assert.Equal(FakeNow, result.ClockInTime);
        Assert.Null(result.ClockOutTime);
    }

    [Fact]
    public async Task ClockIn_WithAbsenceToday_ThrowsAbsenceDayConflict()
    {
        var svc = Build(out var db);
        var emp = SeedEmployee(db);
        db.Absences.Add(new Absence
        {
            EmployeeId = emp.EmployeeId,
            Date       = DateOnly.FromDateTime(FakeNow.DateTime),
            Type       = "DayOff",
            CreatedAt  = DateTimeOffset.UtcNow,
            UpdatedAt  = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        var ex = await Assert.ThrowsAsync<ShiftConflictException>(
            () => svc.ClockInAsync(emp.EmployeeId));
        Assert.Equal("AbsenceDay", ex.Code);
    }

    [Fact]
    public async Task ClockIn_WhenAlreadyClockedIn_RedirectsToClockOut()
    {
        var svc = Build(out var db);
        var emp = SeedEmployee(db);
        // Pre-existing open shift
        db.Shifts.Add(new Shift
        {
            EmployeeId  = emp.EmployeeId,
            ClockInTime = FakeNow.AddHours(-3),
            Status      = "Open",
            CreatedAt   = DateTimeOffset.UtcNow,
            UpdatedAt   = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        var result = await svc.ClockInAsync(emp.EmployeeId);

        Assert.Equal("Closed", result.Status);
        Assert.NotNull(result.ClockOutTime);
    }

    // ── ClockOut ───────────────────────────────────────────────────────────────

    [Fact]
    public async Task ClockOut_WithOpenShift_ClosesShiftAndCalculatesDuration()
    {
        var clockIn = FakeNow.AddHours(-2);
        var svc = Build(out var db, MockTime(FakeNow));
        var emp = SeedEmployee(db);
        db.Shifts.Add(new Shift
        {
            EmployeeId  = emp.EmployeeId,
            ClockInTime = clockIn,
            Status      = "Open",
            CreatedAt   = DateTimeOffset.UtcNow,
            UpdatedAt   = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        var result = await svc.ClockOutAsync(emp.EmployeeId);

        Assert.Equal("Closed", result.Status);
        Assert.Equal(120, result.DurationMinutes);
        Assert.Equal(FakeNow, result.ClockOutTime);
    }

    [Fact]
    public async Task ClockOut_WithOpenBreak_AutoClosesBreakBeforeClockOut()
    {
        var clockIn   = FakeNow.AddHours(-2);
        var breakStart = FakeNow.AddHours(-1);
        var svc = Build(out var db, MockTime(FakeNow));
        var emp = SeedEmployee(db);
        var shift = new Shift
        {
            EmployeeId  = emp.EmployeeId,
            ClockInTime = clockIn,
            Status      = "Open",
            CreatedAt   = DateTimeOffset.UtcNow,
            UpdatedAt   = DateTimeOffset.UtcNow,
        };
        db.Shifts.Add(shift);
        await db.SaveChangesAsync();
        db.Breaks.Add(new Break
        {
            ShiftId   = shift.ShiftId,
            StartTime = breakStart,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        var result = await svc.ClockOutAsync(emp.EmployeeId);

        // Gross = 120 min, break = 60 min → net = 60 min
        Assert.Equal(60, result.DurationMinutes);
        Assert.Equal(60, result.TotalBreakMinutes);
    }

    [Fact]
    public async Task ClockOut_NotClockedIn_ThrowsNotClockedInConflict()
    {
        var svc = Build(out var db);
        var emp = SeedEmployee(db);

        var ex = await Assert.ThrowsAsync<ShiftConflictException>(
            () => svc.ClockOutAsync(emp.EmployeeId));
        Assert.Equal("NotClockedIn", ex.Code);
    }

    // ── GetCurrentShift ────────────────────────────────────────────────────────

    [Fact]
    public async Task GetCurrentShift_WhenClockedIn_ReturnsOpenShift()
    {
        var svc = Build(out var db);
        var emp = SeedEmployee(db);
        db.Shifts.Add(new Shift
        {
            EmployeeId  = emp.EmployeeId,
            ClockInTime = FakeNow,
            Status      = "Open",
            CreatedAt   = DateTimeOffset.UtcNow,
            UpdatedAt   = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        var result = await svc.GetCurrentShiftAsync(emp.EmployeeId);

        Assert.NotNull(result);
        Assert.Equal("Open", result.Status);
    }

    [Fact]
    public async Task GetCurrentShift_NotClockedIn_ReturnsNull()
    {
        var svc = Build(out var db);
        var emp = SeedEmployee(db);

        var result = await svc.GetCurrentShiftAsync(emp.EmployeeId);

        Assert.Null(result);
    }

    // ── GetHistory ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetHistory_ReturnsOnlyClosedShiftsForEmployee()
    {
        var svc = Build(out var db);
        var emp = SeedEmployee(db);
        db.Shifts.AddRange(
            new Shift { EmployeeId = emp.EmployeeId, ClockInTime = FakeNow.AddDays(-1), Status = "Closed", DurationMinutes = 480, CreatedAt = DateTimeOffset.UtcNow, UpdatedAt = DateTimeOffset.UtcNow },
            new Shift { EmployeeId = emp.EmployeeId, ClockInTime = FakeNow.AddDays(-2), Status = "ForceClosed", DurationMinutes = 200, CreatedAt = DateTimeOffset.UtcNow, UpdatedAt = DateTimeOffset.UtcNow },
            new Shift { EmployeeId = emp.EmployeeId, ClockInTime = FakeNow, Status = "Open", CreatedAt = DateTimeOffset.UtcNow, UpdatedAt = DateTimeOffset.UtcNow }
        );
        await db.SaveChangesAsync();

        var result = await svc.GetHistoryAsync(emp.EmployeeId, 1, 20, null, null);

        Assert.Equal(2, result.Total);
        Assert.All(result.Items, s => Assert.NotEqual("Open", s.Status));
    }

    [Fact]
    public async Task GetHistory_Pagination_RespectsPageSize()
    {
        var svc = Build(out var db);
        var emp = SeedEmployee(db);
        for (var i = 1; i <= 5; i++)
            db.Shifts.Add(new Shift
            {
                EmployeeId    = emp.EmployeeId,
                ClockInTime   = FakeNow.AddDays(-i),
                Status        = "Closed",
                DurationMinutes = 480,
                CreatedAt     = DateTimeOffset.UtcNow,
                UpdatedAt     = DateTimeOffset.UtcNow,
            });
        await db.SaveChangesAsync();

        var page1 = await svc.GetHistoryAsync(emp.EmployeeId, 1, 3, null, null);
        var page2 = await svc.GetHistoryAsync(emp.EmployeeId, 2, 3, null, null);

        Assert.Equal(5, page1.Total);
        Assert.Equal(3, page1.Items.Count);
        Assert.Equal(2, page2.Items.Count);
    }

    // ── GetSummary ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetSummary_Week_SumsDurationOfClosedShifts()
    {
        var svc = Build(out var db);
        var emp = SeedEmployee(db);
        db.Shifts.AddRange(
            new Shift { EmployeeId = emp.EmployeeId, ClockInTime = DateTimeOffset.UtcNow.AddDays(-1), Status = "Closed", DurationMinutes = 300, CreatedAt = DateTimeOffset.UtcNow, UpdatedAt = DateTimeOffset.UtcNow },
            new Shift { EmployeeId = emp.EmployeeId, ClockInTime = DateTimeOffset.UtcNow.AddDays(-2), Status = "Closed", DurationMinutes = 300, CreatedAt = DateTimeOffset.UtcNow, UpdatedAt = DateTimeOffset.UtcNow }
        );
        await db.SaveChangesAsync();

        var result = await svc.GetSummaryAsync(emp.EmployeeId, "week");

        Assert.Equal("week", result.Period);
        Assert.Equal(600, result.TotalMinutes);
        Assert.Equal(2, result.ShiftsCount);
        Assert.Equal(300, result.AverageMinutes);
    }

    [Fact]
    public async Task GetSummary_WithAbsenceDays_Adds480MinPerAbsence()
    {
        var svc = Build(out var db);
        var emp = SeedEmployee(db);
        // 1 shift = 300 min, 1 absence = +480 min
        db.Shifts.Add(new Shift { EmployeeId = emp.EmployeeId, ClockInTime = DateTimeOffset.UtcNow.AddDays(-1), Status = "Closed", DurationMinutes = 300, CreatedAt = DateTimeOffset.UtcNow, UpdatedAt = DateTimeOffset.UtcNow });
        db.Absences.Add(new Absence { EmployeeId = emp.EmployeeId, Date = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-3)), Type = "DayOff", CreatedAt = DateTimeOffset.UtcNow, UpdatedAt = DateTimeOffset.UtcNow });
        await db.SaveChangesAsync();

        var result = await svc.GetSummaryAsync(emp.EmployeeId, "week");

        Assert.Equal(780, result.TotalMinutes); // 300 + 480
    }

    // ── ForceClose ─────────────────────────────────────────────────────────────

    [Fact]
    public async Task ForceClose_OpenShift_SetsForceClosedStatus()
    {
        var svc = Build(out var db, MockTime(FakeNow));
        var emp = SeedEmployee(db);
        var shift = new Shift
        {
            EmployeeId  = emp.EmployeeId,
            ClockInTime = FakeNow.AddHours(-8),
            Status      = "Open",
            CreatedAt   = DateTimeOffset.UtcNow,
            UpdatedAt   = DateTimeOffset.UtcNow,
        };
        db.Shifts.Add(shift);
        await db.SaveChangesAsync();

        var result = await svc.ForceCloseAsync(shift.ShiftId, adminId: 99, "Admin override");

        Assert.Equal("ForceClosed", result.Status);
        Assert.Equal("Admin override", result.ForcedCloseReason);
    }

    [Fact]
    public async Task ForceClose_NonOpenShift_ThrowsNotOpenConflict()
    {
        var svc = Build(out var db);
        var emp = SeedEmployee(db);
        var shift = new Shift
        {
            EmployeeId      = emp.EmployeeId,
            ClockInTime     = FakeNow.AddHours(-8),
            ClockOutTime    = FakeNow.AddHours(-1),
            Status          = "Closed",
            DurationMinutes = 420,
            CreatedAt       = DateTimeOffset.UtcNow,
            UpdatedAt       = DateTimeOffset.UtcNow,
        };
        db.Shifts.Add(shift);
        await db.SaveChangesAsync();

        var ex = await Assert.ThrowsAsync<ShiftConflictException>(
            () => svc.ForceCloseAsync(shift.ShiftId, 99, "reason"));
        Assert.Equal("NotOpen", ex.Code);
    }

    [Fact]
    public async Task ForceClose_MissingShift_ThrowsNotFoundException()
    {
        var svc = Build(out var db);

        await Assert.ThrowsAsync<NotFoundException>(
            () => svc.ForceCloseAsync(shiftId: 9999, adminId: 99, "reason"));
    }

    // ── AutoCloseOvernight ─────────────────────────────────────────────────────

    [Fact]
    public async Task AutoCloseOvernight_ShiftsOlderThan16h_GetForceClosed()
    {
        var svc = Build(out var db, MockTime(FakeNow));
        var emp = SeedEmployee(db);
        // Use real UtcNow — the method cutoff is based on DateTimeOffset.UtcNow, not FakeNow
        db.Shifts.Add(new Shift
        {
            EmployeeId  = emp.EmployeeId,
            ClockInTime = DateTimeOffset.UtcNow.AddHours(-20), // 20 h ago > 16 h threshold
            Status      = "Open",
            CreatedAt   = DateTimeOffset.UtcNow,
            UpdatedAt   = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        await svc.AutoCloseOvernightShiftsAsync();

        var shift = await db.Shifts.FirstAsync();
        Assert.Equal("ForceClosed", shift.Status);
        Assert.Contains("Auto-closed", shift.ForcedCloseReason);
    }

    [Fact]
    public async Task AutoCloseOvernight_RecentShifts_AreNotTouched()
    {
        var svc = Build(out var db, MockTime(FakeNow));
        var emp = SeedEmployee(db);
        // Use real UtcNow — the method cutoff is based on DateTimeOffset.UtcNow, not FakeNow
        db.Shifts.Add(new Shift
        {
            EmployeeId  = emp.EmployeeId,
            ClockInTime = DateTimeOffset.UtcNow.AddHours(-4), // only 4 h ago < 16 h
            Status      = "Open",
            CreatedAt   = DateTimeOffset.UtcNow,
            UpdatedAt   = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();

        await svc.AutoCloseOvernightShiftsAsync();

        var shift = await db.Shifts.FirstAsync();
        Assert.Equal("Open", shift.Status);
    }
}
