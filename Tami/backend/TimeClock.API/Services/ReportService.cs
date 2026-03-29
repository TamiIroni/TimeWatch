using CsvHelper;
using CsvHelper.Configuration;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using TimeClock.API.Data;

namespace TimeClock.API.Services;

public interface IReportService
{
    Task<byte[]> ExportShiftsCsvAsync(DateTimeOffset? from, DateTimeOffset? to);
}

public class ReportService : IReportService
{
    private readonly AppDbContext _db;

    public ReportService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<byte[]> ExportShiftsCsvAsync(DateTimeOffset? from, DateTimeOffset? to)
    {
        var query = _db.Shifts.Include(s => s.Employee).AsQueryable();
        if (from.HasValue) query = query.Where(s => s.ClockInTime >= from.Value);
        if (to.HasValue) query = query.Where(s => s.ClockInTime <= to.Value);

        var shifts = await query.OrderByDescending(s => s.ClockInTime).ToListAsync();

        using var ms = new MemoryStream();
        using var writer = new StreamWriter(ms);
        using var csv = new CsvWriter(writer, new CsvConfiguration(CultureInfo.InvariantCulture));

        csv.WriteHeader<ShiftCsvRow>();
        csv.NextRecord();

        foreach (var s in shifts)
        {
            csv.WriteRecord(new ShiftCsvRow(
                s.ShiftId,
                s.Employee?.ExternalId ?? "",
                $"{s.Employee?.FirstName} {s.Employee?.LastName}",
                s.Employee?.Email ?? "",
                s.ClockInTime.ToString("yyyy-MM-dd HH:mm:ss zzz"),
                s.ClockOutTime?.ToString("yyyy-MM-dd HH:mm:ss zzz") ?? "",
                s.DurationMinutes.HasValue ? $"{s.DurationMinutes / 60}h {s.DurationMinutes % 60}m" : "",
                s.Status,
                s.ForcedCloseReason ?? ""
            ));
            csv.NextRecord();
        }

        await writer.FlushAsync();
        return ms.ToArray();
    }
}

public record ShiftCsvRow(
    int ShiftId,
    string EmployeeId,
    string EmployeeName,
    string Email,
    string ClockIn,
    string ClockOut,
    string Duration,
    string Status,
    string Notes
);
