using System.Text.Json;

namespace TimeClock.API.Services;

public interface ITimeService
{
    Task<ZurichTimeResult> GetZurichTimeAsync();
}

public record ZurichTimeResult(
    DateTimeOffset DateTime,
    bool DstActive,
    string Source
);

public class TimeService : ITimeService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<TimeService> _logger;

    private static readonly string TimeApiUrl =
        "https://timeapi.io/api/time/current/zone?timeZone=Europe%2FZurich";
    private static readonly string WorldTimeApiUrl =
        "https://worldtimeapi.org/api/timezone/Europe/Zurich";

    public TimeService(IHttpClientFactory httpClientFactory, ILogger<TimeService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task<ZurichTimeResult> GetZurichTimeAsync()
    {
        // Try primary: timeapi.io
        try
        {
            var result = await FetchFromTimeApiAsync();
            _logger.LogDebug("Time fetched from timeapi.io: {Time}", result.DateTime);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Primary time API (timeapi.io) failed, trying fallback");
        }

        // Try fallback: worldtimeapi.org
        try
        {
            var result = await FetchFromWorldTimeApiAsync();
            _logger.LogWarning("Time fetched from fallback worldtimeapi.org: {Time}", result.DateTime);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fallback time API (worldtimeapi.org) also failed");
        }

        // Both APIs failed — never silently use server time
        throw new TimeServiceUnavailableException("Both time APIs are unavailable. Cannot determine Zurich time.");
    }

    private async Task<ZurichTimeResult> FetchFromTimeApiAsync()
    {
        using var client = _httpClientFactory.CreateClient("TimeApi");
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(3));

        var response = await client.GetAsync(TimeApiUrl, cts.Token);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cts.Token);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        // timeapi.io returns: { "dateTime": "2024-01-15T14:30:00.123", "timeZone": "Europe/Zurich", "dstActive": true }
        var dateTimeStr = root.GetProperty("dateTime").GetString()!;
        var dstActive = root.TryGetProperty("dstActive", out var dst) && dst.GetBoolean();

        // Parse and attach +01:00 or +02:00 based on DST
        var offset = dstActive ? TimeSpan.FromHours(2) : TimeSpan.FromHours(1);
        var dt = DateTime.Parse(dateTimeStr, null, System.Globalization.DateTimeStyles.AssumeUniversal);
        var dto = new DateTimeOffset(dt, offset);

        return new ZurichTimeResult(dto, dstActive, "timeapi.io");
    }

    private async Task<ZurichTimeResult> FetchFromWorldTimeApiAsync()
    {
        using var client = _httpClientFactory.CreateClient("TimeApi");
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(3));

        var response = await client.GetAsync(WorldTimeApiUrl, cts.Token);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cts.Token);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        // worldtimeapi.org returns: { "datetime": "2024-01-15T14:30:00.123456+01:00", "dst": true }
        var dateTimeStr = root.GetProperty("datetime").GetString()!;
        var dstActive = root.TryGetProperty("dst", out var dst) && dst.GetBoolean();
        var dto = DateTimeOffset.Parse(dateTimeStr);

        return new ZurichTimeResult(dto, dstActive, "worldtimeapi.org");
    }
}

public class TimeServiceUnavailableException : Exception
{
    public TimeServiceUnavailableException(string message) : base(message) { }
}
