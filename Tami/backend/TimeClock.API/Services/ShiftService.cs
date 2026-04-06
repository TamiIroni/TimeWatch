using Microsoft.EntityFrameworkCore;
using TimeClock.API.Data;
using TimeClock.API.Data.Entities;
using TimeClock.API.DTOs;

namespace TimeClock.API.Services;

public interface IShiftService
{
    Task<ShiftDto> ClockInAsync(int employeeId);
    Task<ShiftDto> ClockOutAsync(int employeeId);
    Task<ShiftDto?> GetCurrentShiftAsync(int employeeId);
    Task<PagedResult<ShiftDto>> GetHistoryAsync(int employeeId, int page, int pageSize, DateTimeOffset? from, DateTimeOffset? to);
    Task<ShiftSummaryDto> GetSummaryAsync(int employeeId, string period);
    Task<ShiftDto> ForceCloseAsync(int shiftId, int adminId, string reason);
    Task<PagedResult<ShiftDto>> GetAllShiftsAsync(int page, int pageSize, DateTimeOffset? from, DateTimeOffset? to);
    Task AutoCloseOvernightShiftsAsync();
}

public class ShiftService : IShiftService
{
    private readonly AppDbContext _db;
    private readonly ITimeService _timeService;

    public ShiftService(AppDbContext db, ITimeService timeService)
    {
        _db = db;
        _timeService = timeService;
    }

    public async Task<ShiftDto> ClockInAsync(int employeeId)
    {
        // If already clocked in, treat the second clock-in as a clock-out
        var existing = await _db.Shifts
            .AnyAsync(s => s.EmployeeId == employeeId && s.Status == "Open");

        if (existing)
            return await ClockOutAsync(employeeId);

        var now = await _timeService.GetZurichTimeAsync();
        var today = DateOnly.FromDateTime(now.DateTime.DateTime);

        // Block clock-in when the employee has a day-off or sick-day recorded today
        var hasAbsence = await _db.Absences
            .AnyAsync(a => a.EmployeeId == employeeId && a.Date == today);
        if (hasAbsence)
            throw new ShiftConflictException("AbsenceDay", "You cannot clock in on a day off or sick day.");

        var shift = new Shift
        {
            EmployeeId = employeeId,
            ClockInTime = now.DateTime,
            Status = "Open",
            CreatedAt = now.DateTime,
            UpdatedAt = now.DateTime,
        };

        _db.Shifts.Add(shift);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Filtered unique index violation — race condition: another request clocked in first.
            // Detach the failed entity and redirect to clock-out.
            _db.Entry(shift).State = EntityState.Detached;
            return await ClockOutAsync(employeeId);
        }

        return MapShift(shift);
    }

    public async Task<ShiftDto> ClockOutAsync(int employeeId)
    {
        var shift = await _db.Shifts
            .Include(s => s.Breaks)
            .FirstOrDefaultAsync(s => s.EmployeeId == employeeId && s.Status == "Open");

        if (shift == null)
            throw new ShiftConflictException("NotClockedIn", "You are not currently clocked in.");

        var now = await _timeService.GetZurichTimeAsync();

        // Auto-close any open break before clocking out
        var openBreak = shift.Breaks.FirstOrDefault(b => b.EndTime == null);
        if (openBreak != null)
        {
            openBreak.EndTime = now.DateTime;
            openBreak.DurationMinutes = (int)(now.DateTime - openBreak.StartTime).TotalMinutes;
            openBreak.UpdatedAt = now.DateTime;
        }

        var totalBreakMinutes = shift.Breaks.Sum(b => b.DurationMinutes ?? 0);
        var grossMinutes = (int)(now.DateTime - shift.ClockInTime).TotalMinutes;

        shift.ClockOutTime = now.DateTime;
        shift.Status = "Closed";
        shift.DurationMinutes = Math.Max(0, grossMinutes - totalBreakMinutes);
        shift.UpdatedAt = now.DateTime;

        await _db.SaveChangesAsync();

        return MapShift(shift);
    }

    public async Task<ShiftDto?> GetCurrentShiftAsync(int employeeId)
    {
        var shift = await _db.Shifts
            .Include(s => s.Breaks)
            .FirstOrDefaultAsync(s => s.EmployeeId == employeeId && s.Status == "Open");

        return shift == null ? null : MapShift(shift);
    }

    public async Task<PagedResult<ShiftDto>> GetHistoryAsync(int employeeId, int page, int pageSize, DateTimeOffset? from, DateTimeOffset? to)
    {
        var query = _db.Shifts
            .Where(s => s.EmployeeId == employeeId && s.Status != "Open");

        if (from.HasValue) query = query.Where(s => s.ClockInTime >= from.Value);
        if (to.HasValue) query = query.Where(s => s.ClockInTime <= to.Value);

        var total = await query.CountAsync();
        var items = await query
            .Include(s => s.Breaks)
            .OrderByDescending(s => s.ClockInTime)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<ShiftDto>(items.Select(MapShift).ToList(), total, page, pageSize);
    }

    public async Task<ShiftSummaryDto> GetSummaryAsync(int employeeId, string period)
    {
        var now = DateTimeOffset.UtcNow;
        DateTimeOffset from = period switch
        {
            "week" => now.AddDays(-7),
            "month" => now.AddDays(-30),
            _ => now.AddDays(-7)
        };

        var shifts = await _db.Shifts
            .Where(s => s.EmployeeId == employeeId && s.Status == "Closed" && s.ClockInTime >= from)
            .ToListAsync();

        var totalMinutes = shifts.Sum(s => s.DurationMinutes ?? 0);
        var count = shifts.Count;

        // Add 8 hours (480 min) for each absence day within the period
        var fromDate = DateOnly.FromDateTime(from.UtcDateTime);
        var absenceCount = await _db.Absences
            .CountAsync(a => a.EmployeeId == employeeId && a.Date >= fromDate);
        totalMinutes += absenceCount * 480;

        return new ShiftSummaryDto(period, totalMinutes, count, count > 0 ? totalMinutes / count : 0);
    }

    public async Task<ShiftDto> ForceCloseAsync(int shiftId, int adminId, string reason)
    {
        var shift = await _db.Shifts
            .Include(s => s.Breaks)
            .FirstOrDefaultAsync(s => s.ShiftId == shiftId)
            ?? throw new NotFoundException("Shift not found.");

        if (shift.Status != "Open")
            throw new ShiftConflictException("NotOpen", "Shift is not open.");

        var now = await _timeService.GetZurichTimeAsync();

        var openBreak = shift.Breaks.FirstOrDefault(b => b.EndTime == null);
        if (openBreak != null)
        {
            openBreak.EndTime = now.DateTime;
            openBreak.DurationMinutes = (int)(now.DateTime - openBreak.StartTime).TotalMinutes;
            openBreak.UpdatedAt = now.DateTime;
        }

        var totalBreakMinutes = shift.Breaks.Sum(b => b.DurationMinutes ?? 0);
        var grossMinutes = (int)(now.DateTime - shift.ClockInTime).TotalMinutes;

        shift.ClockOutTime = now.DateTime;
        shift.Status = "ForceClosed";
        shift.ForcedCloseReason = reason;
        shift.DurationMinutes = Math.Max(0, grossMinutes - totalBreakMinutes);
        shift.UpdatedAt = now.DateTime;

        await _db.SaveChangesAsync();

        return MapShift(shift);
    }

    public async Task<PagedResult<ShiftDto>> GetAllShiftsAsync(int page, int pageSize, DateTimeOffset? from, DateTimeOffset? to)
    {
        var query = _db.Shifts.Include(s => s.Employee).Include(s => s.Breaks).AsQueryable();

        if (from.HasValue) query = query.Where(s => s.ClockInTime >= from.Value);
        if (to.HasValue) query = query.Where(s => s.ClockInTime <= to.Value);

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(s => s.ClockInTime)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<ShiftDto>(items.Select(MapShift).ToList(), total, page, pageSize);
    }

    public async Task AutoCloseOvernightShiftsAsync()
    {
        var cutoff = DateTimeOffset.UtcNow.AddHours(-16);
        var staleShifts = await _db.Shifts
            .Include(s => s.Breaks)
            .Where(s => s.Status == "Open" && s.ClockInTime < cutoff)
            .ToListAsync();

        if (!staleShifts.Any()) return;

        DateTimeOffset? now = null;
        try { now = (await _timeService.GetZurichTimeAsync()).DateTime; }
        catch { now = DateTimeOffset.UtcNow; } // background job fallback is acceptable

        foreach (var shift in staleShifts)
        {
            var openBreak = shift.Breaks.FirstOrDefault(b => b.EndTime == null);
            if (openBreak != null)
            {
                openBreak.EndTime = now!.Value;
                openBreak.DurationMinutes = (int)(now!.Value - openBreak.StartTime).TotalMinutes;
                openBreak.UpdatedAt = now!.Value;
            }

            var totalBreakMinutes = shift.Breaks.Sum(b => b.DurationMinutes ?? 0);
            var grossMinutes = (int)(now!.Value - shift.ClockInTime).TotalMinutes;

            shift.ClockOutTime = now!.Value;
            shift.Status = "ForceClosed";
            shift.ForcedCloseReason = "Auto-closed by system: shift open more than 16 hours";
            shift.DurationMinutes = Math.Max(0, grossMinutes - totalBreakMinutes);
            shift.UpdatedAt = now!.Value;
        }

        await _db.SaveChangesAsync();
    }

    private static ShiftDto MapShift(Shift s) => new(
        s.ShiftId,
        s.EmployeeId,
        s.Employee?.FirstName + " " + s.Employee?.LastName,
        s.ClockInTime,
        s.ClockOutTime,
        s.DurationMinutes,
        s.Status,
        s.ForcedCloseReason,
        s.Breaks?.Sum(b => b.DurationMinutes ?? 0) ?? 0
    );
}

public class ShiftConflictException : Exception
{
    public string Code { get; }
    public ShiftConflictException(string code, string message) : base(message) { Code = code; }
}

public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }
}
