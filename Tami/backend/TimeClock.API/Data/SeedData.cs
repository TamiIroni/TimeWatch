using TimeClock.API.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace TimeClock.API.Data;

public static class SeedData
{
    public static async Task InitializeAsync(AppDbContext db)
    {
        if (await db.Employees.AnyAsync()) return;

        var now = DateTimeOffset.UtcNow;

        var admin1 = new Employee
        {
            FirstName = "Alice", LastName = "Admin",
            Email = "alice@timeclock.demo",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!", 12),
            Role = "Admin", RequirePasswordChange = false,
            IsActive = true, CreatedAt = now, UpdatedAt = now,
        };
        var admin2 = new Employee
        {
            FirstName = "Bob", LastName = "Boss",
            Email = "bob@timeclock.demo",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!", 12),
            Role = "Admin", RequirePasswordChange = false,
            IsActive = true, CreatedAt = now, UpdatedAt = now,
        };
        var emp1 = new Employee
        {
            FirstName = "Carol", LastName = "Clark",
            Email = "carol@timeclock.demo",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Employee123!", 12),
            Role = "Employee", RequirePasswordChange = false,
            IsActive = true, CreatedAt = now, UpdatedAt = now,
        };
        var emp2 = new Employee
        {
            FirstName = "Dave", LastName = "Davis",
            Email = "dave@timeclock.demo",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Employee123!", 12),
            Role = "Employee", RequirePasswordChange = false,
            IsActive = true, CreatedAt = now, UpdatedAt = now,
        };
        var emp3 = new Employee
        {
            FirstName = "Eve", LastName = "Evans",
            Email = "eve@timeclock.demo",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Employee123!", 12),
            Role = "Employee", RequirePasswordChange = false,
            IsActive = true, CreatedAt = now, UpdatedAt = now,
        };
        var emp4 = new Employee
        {
            FirstName = "Frank", LastName = "Foster",
            Email = "frank@timeclock.demo",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Employee123!", 12),
            Role = "Employee", RequirePasswordChange = false,
            IsActive = true, CreatedAt = now, UpdatedAt = now,
        };
        var emp5 = new Employee
        {
            FirstName = "Grace", LastName = "Green",
            Email = "grace@timeclock.demo",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Employee123!", 12),
            Role = "Employee", RequirePasswordChange = false,
            IsActive = true, CreatedAt = now, UpdatedAt = now,
        };

        db.Employees.AddRange(admin1, admin2, emp1, emp2, emp3, emp4, emp5);
        await db.SaveChangesAsync();

        // Seed 2 weeks of shift history for emp1
        var rng = new Random(42);
        var employees = new[] { emp1, emp2, emp3, emp4, emp5 };
        for (int day = 14; day >= 1; day--)
        {
            foreach (var emp in employees)
            {
                if (rng.NextDouble() < 0.8) // 80% chance worked that day
                {
                    var clockIn = now.AddDays(-day).Date.AddHours(8 + rng.Next(0, 2)).AddMinutes(rng.Next(0, 30));
                    var durationMin = 450 + rng.Next(0, 60); // 7.5-8.5 hours
                    var clockOut = clockIn.AddMinutes(durationMin);
                    db.Shifts.Add(new Shift
                    {
                        EmployeeId = emp.EmployeeId,
                        ClockInTime = new DateTimeOffset(clockIn, TimeSpan.FromHours(1)),
                        ClockOutTime = new DateTimeOffset(clockOut, TimeSpan.FromHours(1)),
                        DurationMinutes = durationMin,
                        Status = "Closed",
                        CreatedAt = new DateTimeOffset(clockIn, TimeSpan.FromHours(1)),
                        UpdatedAt = new DateTimeOffset(clockOut, TimeSpan.FromHours(1)),
                    });
                }
            }
        }

        await db.SaveChangesAsync();
    }
}
