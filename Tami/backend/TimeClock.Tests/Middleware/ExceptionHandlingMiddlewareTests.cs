using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using TimeClock.API.Middleware;
using TimeClock.API.Services;
using Xunit;

namespace TimeClock.Tests.Middleware;

public class ExceptionHandlingMiddlewareTests
{
    private static async Task<(int Status, string Code, string Message)> InvokeWith(Exception ex)
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        var middleware = new ExceptionHandlingMiddleware(
            _ => throw ex,
            NullLogger<ExceptionHandlingMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
        var doc  = JsonDocument.Parse(body).RootElement;

        return (
            context.Response.StatusCode,
            doc.GetProperty("code").GetString()!,
            doc.GetProperty("message").GetString()!
        );
    }

    [Fact]
    public async Task UnauthorizedException_Returns401Unauthorized()
    {
        var (status, code, _) = await InvokeWith(new UnauthorizedException("bad creds"));

        Assert.Equal(401, status);
        Assert.Equal("Unauthorized", code);
    }

    [Fact]
    public async Task ShiftConflictException_Returns409WithCode()
    {
        var (status, code, _) = await InvokeWith(
            new ShiftConflictException("AbsenceDay", "Day off"));

        Assert.Equal(409, status);
        Assert.Equal("AbsenceDay", code);
    }

    [Fact]
    public async Task TimeServiceUnavailableException_Returns503()
    {
        var (status, code, _) = await InvokeWith(
            new TimeServiceUnavailableException("both failed"));

        Assert.Equal(503, status);
        Assert.Equal("TimeServiceUnavailable", code);
    }

    [Fact]
    public async Task NotFoundException_Returns404()
    {
        var (status, code, _) = await InvokeWith(new NotFoundException("not found"));

        Assert.Equal(404, status);
        Assert.Equal("NotFound", code);
    }

    [Fact]
    public async Task ConflictException_Returns409Conflict()
    {
        var (status, code, _) = await InvokeWith(new ConflictException("email taken"));

        Assert.Equal(409, status);
        Assert.Equal("Conflict", code);
    }

    [Fact]
    public async Task UnhandledException_Returns500InternalServerError()
    {
        var (status, code, _) = await InvokeWith(new InvalidOperationException("oops"));

        Assert.Equal(500, status);
        Assert.Equal("InternalServerError", code);
    }

    [Fact]
    public async Task ResponseContentType_IsApplicationJson()
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        var mw = new ExceptionHandlingMiddleware(
            _ => throw new NotFoundException("x"),
            NullLogger<ExceptionHandlingMiddleware>.Instance);

        await mw.InvokeAsync(context);

        Assert.Equal("application/json", context.Response.ContentType);
    }

    [Fact]
    public async Task NoException_PassesThrough()
    {
        var context  = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        var reached  = false;

        var mw = new ExceptionHandlingMiddleware(
            _ => { reached = true; return Task.CompletedTask; },
            NullLogger<ExceptionHandlingMiddleware>.Instance);

        await mw.InvokeAsync(context);

        Assert.True(reached);
        Assert.Equal(200, context.Response.StatusCode);
    }
}
