using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TimeClock.API.Services;

namespace TimeClock.API.Controllers;

[ApiController]
[Route("api/time")]
[Authorize]
public class TimeController : ControllerBase
{
    private readonly ITimeService _time;

    public TimeController(ITimeService time)
    {
        _time = time;
    }

    [HttpGet("current")]
    public async Task<IActionResult> GetCurrent()
    {
        var result = await _time.GetZurichTimeAsync();
        return Ok(new
        {
            zurichTime = result.DateTime,
            timeZone = "Europe/Zurich",
            dstActive = result.DstActive,
            source = result.Source,
        });
    }
}
