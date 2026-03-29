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
}

public class AdminService : IAdminService
{
    private readonly AppDbContext _db;

    public AdminService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<EmployeeStatusDto>> GetEmployeeStatusAsync()
    {
        var employees = await _db.Employees
            .Where(e => e.IsActive && e.Role == "Employee")
            .Include(e => e.Shifts.Where(s => s.Status == "Open"))
            .OrderBy(e => e.LastName)
            .ToListAsync();

        return employees.Select(e =>
        {
            var openShift = e.Shifts.FirstOrDefault();
            return new EmployeeStatusDto(
                e.EmployeeId,
                e.ExternalId,
                e.FirstName,
                e.LastName,
                openShift != null,
                openShift?.ClockInTime,
                openShift?.ShiftId
            );
        }).ToList();
    }

    public async Task<PagedResult<EmployeeDto>> GetEmployeesAsync(int page, int pageSize)
    {
        var total = await _db.Employees.CountAsync();
        var items = await _db.Employees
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
}

public class ConflictException : Exception
{
    public ConflictException(string message) : base(message) { }
}
