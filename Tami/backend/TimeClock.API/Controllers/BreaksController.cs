using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TimeClock.API.Services;

namespace TimeClock.API.Controllers;

[ApiController]
[Route("api/breaks")]
[Authorize]
public class BreaksController : ControllerBase
{
    private readonly IBreakService _breaks;

    public BreaksController(IBreakService breaks)
    {
        _breaks = breaks;
    }

    [HttpPost("start")]
    public async Task<IActionResult> StartBreak()
    {
        var b = await _breaks.StartBreakAsync(GetEmployeeId());
        return StatusCode(201, b);
    }

    [HttpPost("end")]
    public async Task<IActionResult> EndBreak()
    {
        var b = await _breaks.EndBreakAsync(GetEmployeeId());
        return Ok(b);
    }

    [HttpGet("current")]
    public async Task<IActionResult> GetCurrent()
    {
        var b = await _breaks.GetCurrentBreakAsync(GetEmployeeId());
        if (b == null)
            return Ok(new { status = "NoActiveBreak" });
        return Ok(b);
    }

    private int GetEmployeeId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
