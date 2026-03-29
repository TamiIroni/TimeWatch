using System.Text.Json;
using TimeClock.API.Services;

namespace TimeClock.API.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext ctx)
    {
        try
        {
            await _next(ctx);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(ctx, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext ctx, Exception ex)
    {
        _logger.LogError(ex, "Unhandled exception");

        var (status, code, message) = ex switch
        {
            UnauthorizedException e => (401, "Unauthorized", e.Message),
            ShiftConflictException e => (409, e.Code, e.Message),
            TimeServiceUnavailableException e => (503, "TimeServiceUnavailable", e.Message),
            NotFoundException e => (404, "NotFound", e.Message),
            ConflictException e => (409, "Conflict", e.Message),
            _ => (500, "InternalServerError", "An unexpected error occurred.")
        };

        ctx.Response.StatusCode = status;
        ctx.Response.ContentType = "application/json";

        var payload = JsonSerializer.Serialize(new { code, message });
        await ctx.Response.WriteAsync(payload);
    }
}
