using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TimeClock.API.Services;

namespace TimeClock.API.Controllers;

[ApiController]
[Route("api/absences")]
[Authorize]
public class AbsencesController : ControllerBase
{
    private readonly IAbsenceService _absences;

    public AbsencesController(IAbsenceService absences)
    {
        _absences = absences;
    }

    [HttpGet("today")]
    public async Task<IActionResult> GetToday()
    {
        var absence = await _absences.GetTodayAbsenceAsync(GetEmployeeId());
        if (absence == null)
            return Ok(new { status = "NoAbsence" });
        return Ok(absence);
    }

    [HttpPost("day-off")]
    public async Task<IActionResult> SetDayOff()
    {
        var absence = await _absences.SetTodayAbsenceAsync(GetEmployeeId(), "DayOff");
        return Ok(absence);
    }

    [HttpPost("sick-day")]
    public async Task<IActionResult> SetSickDay()
    {
        var absence = await _absences.SetTodayAbsenceAsync(GetEmployeeId(), "SickDay");
        return Ok(absence);
    }

    [HttpDelete("today")]
    public async Task<IActionResult> DeleteToday()
    {
        await _absences.DeleteTodayAbsenceAsync(GetEmployeeId());
        return NoContent();
    }

    [HttpGet("history")]
    public async Task<IActionResult> GetHistory(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var result = await _absences.GetHistoryAsync(GetEmployeeId(), page, pageSize);
        return Ok(result);
    }

    private int GetEmployeeId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
