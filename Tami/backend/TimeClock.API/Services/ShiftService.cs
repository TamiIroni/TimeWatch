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
        // Check for existing open shift (belt + suspenders — filtered index is the real guard)
        var existing = await _db.Shifts
            .AnyAsync(s => s.EmployeeId == employeeId && s.Status == "Open");

        if (existing)
            throw new ShiftConflictException("AlreadyClockedIn", "You are already clocked in.");

        var now = await _timeService.GetZurichTimeAsync();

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
            // Filtered unique index violation — race condition
            throw new ShiftConflictException("AlreadyClockedIn", "You are already clocked in.");
        }

        return MapShift(shift);
    }

    public async Task<ShiftDto> ClockOutAsync(int employeeId)
    {
        var shift = await _db.Shifts
            .FirstOrDefaultAsync(s => s.EmployeeId == employeeId && s.Status == "Open");

        if (shift == null)
            throw new ShiftConflictException("NotClockedIn", "You are not currently clocked in.");

        var now = await _timeService.GetZurichTimeAsync();

        shift.ClockOutTime = now.DateTime;
        shift.Status = "Closed";
        shift.DurationMinutes = (int)(now.DateTime - shift.ClockInTime).TotalMinutes;
        shift.UpdatedAt = now.DateTime;

        await _db.SaveChangesAsync();

        return MapShift(shift);
    }

    public async Task<ShiftDto?> GetCurrentShiftAsync(int employeeId)
    {
        var shift = await _db.Shifts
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

        return new ShiftSummaryDto(period, totalMinutes, count, count > 0 ? totalMinutes / count : 0);
    }

    public async Task<ShiftDto> ForceCloseAsync(int shiftId, int adminId, string reason)
    {
        var shift = await _db.Shifts.FindAsync(shiftId)
            ?? throw new NotFoundException("Shift not found.");

        if (shift.Status != "Open")
            throw new ShiftConflictException("NotOpen", "Shift is not open.");

        var now = await _timeService.GetZurichTimeAsync();

        shift.ClockOutTime = now.DateTime;
        shift.Status = "ForceClosed";
        shift.ForcedCloseReason = reason;
        shift.DurationMinutes = (int)(now.DateTime - shift.ClockInTime).TotalMinutes;
        shift.UpdatedAt = now.DateTime;

        await _db.SaveChangesAsync();

        return MapShift(shift);
    }

    public async Task<PagedResult<ShiftDto>> GetAllShiftsAsync(int page, int pageSize, DateTimeOffset? from, DateTimeOffset? to)
    {
        var query = _db.Shifts.Include(s => s.Employee).AsQueryable();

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
            .Where(s => s.Status == "Open" && s.ClockInTime < cutoff)
            .ToListAsync();

        if (!staleShifts.Any()) return;

        DateTimeOffset? now = null;
        try { now = (await _timeService.GetZurichTimeAsync()).DateTime; }
        catch { now = DateTimeOffset.UtcNow; } // background job fallback is acceptable

        foreach (var shift in staleShifts)
        {
            shift.ClockOutTime = now!.Value;
            shift.Status = "ForceClosed";
            shift.ForcedCloseReason = "Auto-closed by system: shift open more than 16 hours";
            shift.DurationMinutes = (int)(now!.Value - shift.ClockInTime).TotalMinutes;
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
        s.ForcedCloseReason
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
