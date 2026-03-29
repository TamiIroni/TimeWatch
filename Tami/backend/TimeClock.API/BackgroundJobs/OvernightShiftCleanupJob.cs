using TimeClock.API.Services;
using TimeZoneConverter;

namespace TimeClock.API.BackgroundJobs;

public class OvernightShiftCleanupJob : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<OvernightShiftCleanupJob> _logger;

    public OvernightShiftCleanupJob(IServiceProvider services, ILogger<OvernightShiftCleanupJob> logger)
    {
        _services = services;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = CalculateDelayUntilNextRun();
            _logger.LogInformation("OvernightShiftCleanupJob sleeping for {Delay}", delay);
            await Task.Delay(delay, stoppingToken);

            try
            {
                using var scope = _services.CreateScope();
                var shiftService = scope.ServiceProvider.GetRequiredService<IShiftService>();
                await shiftService.AutoCloseOvernightShiftsAsync();
                _logger.LogInformation("OvernightShiftCleanupJob completed at {Time}", DateTimeOffset.UtcNow);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "OvernightShiftCleanupJob failed");
            }
        }
    }

    private static TimeSpan CalculateDelayUntilNextRun()
    {
        // Run at 03:00 Europe/Zurich
        var zurichTz = TZConvert.GetTimeZoneInfo("Europe/Zurich");
        var nowZurich = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, zurichTz);
        var nextRun = nowZurich.Date.AddDays(nowZurich.Hour >= 3 ? 1 : 0).AddHours(3);
        var nextRunUtc = TimeZoneInfo.ConvertTimeToUtc(nextRun, zurichTz);
        return nextRunUtc - DateTimeOffset.UtcNow.UtcDateTime;
    }
}
