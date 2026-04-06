using Microsoft.EntityFrameworkCore;
using TimeClock.API.Data;
using TimeClock.API.Data.Entities;
using TimeClock.API.DTOs;

namespace TimeClock.API.Services;

public interface IBreakService
{
    Task<BreakDto> StartBreakAsync(int employeeId);
    Task<BreakDto> EndBreakAsync(int employeeId);
    Task<BreakDto?> GetCurrentBreakAsync(int employeeId);
}

public class BreakService : IBreakService
{
    private readonly AppDbContext _db;
    private readonly ITimeService _timeService;

    public BreakService(AppDbContext db, ITimeService timeService)
    {
        _db = db;
        _timeService = timeService;
    }

    public async Task<BreakDto> StartBreakAsync(int employeeId)
    {
        var shift = await _db.Shifts
            .FirstOrDefaultAsync(s => s.EmployeeId == employeeId && s.Status == "Open")
            ?? throw new ShiftConflictException("NotClockedIn", "You must be clocked in to start a break.");

        var now = await _timeService.GetZurichTimeAsync();

        var breakRecord = new Break
        {
            ShiftId = shift.ShiftId,
            StartTime = now.DateTime,
            CreatedAt = now.DateTime,
            UpdatedAt = now.DateTime,
        };

        _db.Breaks.Add(breakRecord);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Filtered unique index violation — break already active for this shift
            _db.Entry(breakRecord).State = EntityState.Detached;
            throw new ShiftConflictException("BreakAlreadyActive", "You already have an active break.");
        }

        return MapBreak(breakRecord);
    }

    public async Task<BreakDto> EndBreakAsync(int employeeId)
    {
        var shift = await _db.Shifts
            .FirstOrDefaultAsync(s => s.EmployeeId == employeeId && s.Status == "Open")
            ?? throw new ShiftConflictException("NotClockedIn", "You are not currently clocked in.");

        var breakRecord = await _db.Breaks
            .FirstOrDefaultAsync(b => b.ShiftId == shift.ShiftId && b.EndTime == null)
            ?? throw new ShiftConflictException("NoActiveBreak", "You don't have an active break.");

        var now = await _timeService.GetZurichTimeAsync();

        breakRecord.EndTime = now.DateTime;
        breakRecord.DurationMinutes = (int)(now.DateTime - breakRecord.StartTime).TotalMinutes;
        breakRecord.UpdatedAt = now.DateTime;

        await _db.SaveChangesAsync();

        return MapBreak(breakRecord);
    }

    public async Task<BreakDto?> GetCurrentBreakAsync(int employeeId)
    {
        var shift = await _db.Shifts
            .FirstOrDefaultAsync(s => s.EmployeeId == employeeId && s.Status == "Open");

        if (shift == null) return null;

        var breakRecord = await _db.Breaks
            .FirstOrDefaultAsync(b => b.ShiftId == shift.ShiftId && b.EndTime == null);

        return breakRecord == null ? null : MapBreak(breakRecord);
    }

    private static BreakDto MapBreak(Break b) => new(
        b.BreakId,
        b.ShiftId,
        b.StartTime,
        b.EndTime,
        b.DurationMinutes
    );
}
