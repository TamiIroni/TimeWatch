using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TimeClock.API.DTOs;
using TimeClock.API.Services;

namespace TimeClock.API.Controllers;

[ApiController]
[Route("api/shifts")]
[Authorize]
public class ShiftsController : ControllerBase
{
    private readonly IShiftService _shifts;

    public ShiftsController(IShiftService shifts)
    {
        _shifts = shifts;
    }

    [HttpPost("clock-in")]
    public async Task<IActionResult> ClockIn()
    {
        var shift = await _shifts.ClockInAsync(GetEmployeeId());
        // Returns 201 for a new clock-in, 200 when auto-redirected to clock-out
        return shift.Status == "Open" ? StatusCode(201, shift) : Ok(shift);
    }

    [HttpPost("clock-out")]
    public async Task<IActionResult> ClockOut()
    {
        var shift = await _shifts.ClockOutAsync(GetEmployeeId());
        return Ok(shift);
    }

    [HttpGet("current")]
    public async Task<IActionResult> GetCurrent()
    {
        var shift = await _shifts.GetCurrentShiftAsync(GetEmployeeId());
        if (shift == null)
            return Ok(new { status = "NotClockedIn" });
        return Ok(shift);
    }

    [HttpGet("history")]
    public async Task<IActionResult> GetHistory(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] DateTimeOffset? from = null,
        [FromQuery] DateTimeOffset? to = null)
    {
        var result = await _shifts.GetHistoryAsync(GetEmployeeId(), page, pageSize, from, to);
        return Ok(result);
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary([FromQuery] string period = "week")
    {
        var result = await _shifts.GetSummaryAsync(GetEmployeeId(), period);
        return Ok(result);
    }

    private int GetEmployeeId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
