using Microsoft.EntityFrameworkCore;
using TimeClock.API.Data;
using TimeClock.API.Data.Entities;
using TimeClock.API.DTOs;

namespace TimeClock.API.Services;

public interface IAdminService
{
    Task<List<EmployeeStatusDto>> GetEmployeeStatusAsync();
    Task<PagedResult<EmployeeDto>> GetEmployeesAsync(int page, int pageSize);
    Task<EmployeeDto> CreateEmployeeAsync(CreateEmployeeRequest req);
    Task DeleteEmployeeAsync(int id);
}

public class AdminService : IAdminService
{
    private readonly AppDbContext _db;
    private readonly ITimeService _timeService;

    public AdminService(AppDbContext db, ITimeService timeService)
    {
        _db = db;
        _timeService = timeService;
    }

    public async Task<List<EmployeeStatusDto>> GetEmployeeStatusAsync()
    {
        var now = await _timeService.GetZurichTimeAsync();
        var today = DateOnly.FromDateTime(now.DateTime.DateTime);

        var employees = await _db.Employees
            .Where(e => e.IsActive && e.Role == "Employee")
            .Include(e => e.Shifts.Where(s => s.Status == "Open"))
            .OrderBy(e => e.LastName)
            .ToListAsync();

        var employeeIds = employees.Select(e => e.EmployeeId).ToList();
        var absences = await _db.Absences
            .Where(a => a.Date == today && employeeIds.Contains(a.EmployeeId))
            .ToListAsync();
        var absenceMap = absences.ToDictionary(a => a.EmployeeId, a => a.Type);

        return employees.Select(e =>
        {
            var openShift = e.Shifts.FirstOrDefault();
            absenceMap.TryGetValue(e.EmployeeId, out var absenceType);
            return new EmployeeStatusDto(
                e.EmployeeId,
                e.ExternalId,
                e.FirstName,
                e.LastName,
                openShift != null,
                openShift?.ClockInTime,
                openShift?.ShiftId,
                absenceType
            );
        }).ToList();
    }

    public async Task<PagedResult<EmployeeDto>> GetEmployeesAsync(int page, int pageSize)
    {
        var total = await _db.Employees.Where(e => e.IsActive).CountAsync();
        var items = await _db.Employees
            .Where(e => e.IsActive)
            .OrderBy(e => e.LastName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var dtos = items.Select(e => new EmployeeDto(
            e.EmployeeId, e.ExternalId, e.FirstName, e.LastName, e.Email, e.Role, e.RequirePasswordChange
        )).ToList();

        return new PagedResult<EmployeeDto>(dtos, total, page, pageSize);
    }

    public async Task<EmployeeDto> CreateEmployeeAsync(CreateEmployeeRequest req)
    {
        if (await _db.Employees.AnyAsync(e => e.Email == req.Email))
            throw new ConflictException("Email already in use.");

        var employee = new Employee
        {
            FirstName = req.FirstName,
            LastName = req.LastName,
            Email = req.Email,
            Role = req.Role ?? "Employee",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.TemporaryPassword, 12),
            RequirePasswordChange = true,
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
        };

        _db.Employees.Add(employee);
        await _db.SaveChangesAsync();

        return new EmployeeDto(
            employee.EmployeeId, employee.ExternalId, employee.FirstName,
            employee.LastName, employee.Email, employee.Role, employee.RequirePasswordChange
        );
    }

    public async Task DeleteEmployeeAsync(int id)
    {
        var employee = await _db.Employees
            .Include(e => e.Shifts.Where(s => s.Status == "Open"))
            .Include(e => e.RefreshTokens)
            .FirstOrDefaultAsync(e => e.EmployeeId == id)
            ?? throw new NotFoundException($"Employee {id} not found.");

        if (!employee.IsActive)
            throw new NotFoundException($"Employee {id} not found.");

        // Revoke all refresh tokens so they can't log in
        foreach (var token in employee.RefreshTokens.Where(t => t.RevokedAt == null))
            token.RevokedAt = DateTimeOffset.UtcNow;

        employee.IsActive = false;
        employee.UpdatedAt = DateTimeOffset.UtcNow;

        await _db.SaveChangesAsync();
    }
}

public class ConflictException : Exception
{
    public ConflictException(string message) : base(message) { }
}
