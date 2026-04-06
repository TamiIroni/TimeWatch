using Microsoft.EntityFrameworkCore;
using TimeClock.API.Data;
using TimeClock.API.Data.Entities;
using TimeClock.API.DTOs;

namespace TimeClock.API.Services;

public interface IAbsenceService
{
    Task<AbsenceDto?> GetTodayAbsenceAsync(int employeeId);
    Task<AbsenceDto> SetTodayAbsenceAsync(int employeeId, string type);
    Task DeleteTodayAbsenceAsync(int employeeId);
    Task<PagedResult<AbsenceDto>> GetHistoryAsync(int employeeId, int page, int pageSize);
}

public class AbsenceService : IAbsenceService
{
    private readonly AppDbContext _db;
    private readonly ITimeService _timeService;

    public AbsenceService(AppDbContext db, ITimeService timeService)
    {
        _db = db;
        _timeService = timeService;
    }

    public async Task<AbsenceDto?> GetTodayAbsenceAsync(int employeeId)
    {
        var today = await GetZurichTodayAsync();
        var absence = await _db.Absences
            .FirstOrDefaultAsync(a => a.EmployeeId == employeeId && a.Date == today);
        return absence == null ? null : MapAbsence(absence);
    }

    public async Task<AbsenceDto> SetTodayAbsenceAsync(int employeeId, string type)
    {
        var now = await _timeService.GetZurichTimeAsync();
        var today = DateOnly.FromDateTime(now.DateTime.DateTime);

        var existing = await _db.Absences
            .FirstOrDefaultAsync(a => a.EmployeeId == employeeId && a.Date == today);

        if (existing != null)
        {
            existing.Type = type;
            existing.UpdatedAt = now.DateTime;
        }
        else
        {
            existing = new Absence
            {
                EmployeeId = employeeId,
                Date = today,
                Type = type,
                CreatedAt = now.DateTime,
                UpdatedAt = now.DateTime,
            };
            _db.Absences.Add(existing);
        }

        await _db.SaveChangesAsync();
        return MapAbsence(existing);
    }

    public async Task DeleteTodayAbsenceAsync(int employeeId)
    {
        var today = await GetZurichTodayAsync();
        var absence = await _db.Absences
            .FirstOrDefaultAsync(a => a.EmployeeId == employeeId && a.Date == today);

        if (absence == null)
            throw new NotFoundException("No absence record for today.");

        _db.Absences.Remove(absence);
        await _db.SaveChangesAsync();
    }

    public async Task<PagedResult<AbsenceDto>> GetHistoryAsync(int employeeId, int page, int pageSize)
    {
        var query = _db.Absences
            .Where(a => a.EmployeeId == employeeId)
            .OrderByDescending(a => a.Date);

        var total = await query.CountAsync();
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<AbsenceDto>(items.Select(MapAbsence).ToList(), total, page, pageSize);
    }

    private async Task<DateOnly> GetZurichTodayAsync()
    {
        var now = await _timeService.GetZurichTimeAsync();
        return DateOnly.FromDateTime(now.DateTime.DateTime);
    }

    private static AbsenceDto MapAbsence(Absence a) => new(
        a.AbsenceId,
        a.EmployeeId,
        a.Date,
        a.Type,
        a.CreatedAt
    );
}
