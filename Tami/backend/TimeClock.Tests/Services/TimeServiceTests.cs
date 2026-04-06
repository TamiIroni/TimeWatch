using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using TimeClock.API.Services;
using TimeClock.Tests.TestHelpers;
using Xunit;

namespace TimeClock.Tests.Services;

public class TimeServiceTests
{
    private static readonly string TimeApiJson =
        """{"dateTime":"2024-06-15T14:30:00.000","dstActive":true}""";

    private static readonly string WorldTimeApiJson =
        """{"datetime":"2024-06-15T14:30:00.000000+02:00","dst":true}""";

    private static TimeService BuildService(FakeHttpMessageHandler handler)
    {
        // Return a new HttpClient per call — the service disposes each client via `using`
        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient("TimeApi")).Returns(() => new HttpClient(handler));
        return new TimeService(factory.Object, NullLogger<TimeService>.Instance);
    }

    // ── Primary API ────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetZurichTime_PrimaryApiResponds_ReturnsPrimaryResult()
    {
        var handler = new FakeHttpMessageHandler()
            .Respond("timeapi.io", TimeApiJson)
            .Respond("worldtimeapi.org", WorldTimeApiJson);

        var result = await BuildService(handler).GetZurichTimeAsync();

        Assert.Equal("timeapi.io", result.Source);
        Assert.True(result.DstActive);
        Assert.Equal(TimeSpan.FromHours(2), result.DateTime.Offset);
    }

    [Fact]
    public async Task GetZurichTime_PrimaryApiResponds_ParsesDateTimeCorrectly()
    {
        var handler = new FakeHttpMessageHandler()
            .Respond("timeapi.io", TimeApiJson);

        var result = await BuildService(handler).GetZurichTimeAsync();

        Assert.Equal(2024, result.DateTime.Year);
        Assert.Equal(6, result.DateTime.Month);
        Assert.Equal(15, result.DateTime.Day);
        Assert.Equal(14, result.DateTime.Hour);
        Assert.Equal(30, result.DateTime.Minute);
    }

    // ── Fallback API ───────────────────────────────────────────────────────────

    [Fact]
    public async Task GetZurichTime_PrimaryFails_FallsBackToWorldTimeApi()
    {
        var handler = new FakeHttpMessageHandler()
            .RespondError("timeapi.io", HttpStatusCode.ServiceUnavailable)
            .Respond("worldtimeapi.org", WorldTimeApiJson);

        var result = await BuildService(handler).GetZurichTimeAsync();

        Assert.Equal("worldtimeapi.org", result.Source);
        Assert.True(result.DstActive);
    }

    [Fact]
    public async Task GetZurichTime_WorldTimeApiParsesOffsetFromResponse()
    {
        var handler = new FakeHttpMessageHandler()
            .RespondError("timeapi.io", HttpStatusCode.ServiceUnavailable)
            .Respond("worldtimeapi.org", WorldTimeApiJson);

        var result = await BuildService(handler).GetZurichTimeAsync();

        Assert.Equal(TimeSpan.FromHours(2), result.DateTime.Offset);
    }

    // ── Both fail ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetZurichTime_BothApisFail_ThrowsTimeServiceUnavailable()
    {
        var handler = new FakeHttpMessageHandler()
            .RespondError("timeapi.io",     HttpStatusCode.ServiceUnavailable)
            .RespondError("worldtimeapi.org", HttpStatusCode.ServiceUnavailable);

        await Assert.ThrowsAsync<TimeServiceUnavailableException>(
            () => BuildService(handler).GetZurichTimeAsync());
    }

    // ── DST inactive ───────────────────────────────────────────────────────────

    [Fact]
    public async Task GetZurichTime_DstInactive_OffsetIsPlus01()
    {
        const string winterJson = """{"dateTime":"2024-01-15T14:30:00.000","dstActive":false}""";
        var handler = new FakeHttpMessageHandler().Respond("timeapi.io", winterJson);

        var result = await BuildService(handler).GetZurichTimeAsync();

        Assert.False(result.DstActive);
        Assert.Equal(TimeSpan.FromHours(1), result.DateTime.Offset);
    }
}
