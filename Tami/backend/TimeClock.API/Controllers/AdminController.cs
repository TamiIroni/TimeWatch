using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TimeClock.API.DTOs;
using TimeClock.API.Services;

namespace TimeClock.API.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly IAdminService _admin;
    private readonly IShiftService _shifts;
    private readonly IReportService _report;

    public AdminController(IAdminService admin, IShiftService shifts, IReportService report)
    {
        _admin = admin;
        _shifts = shifts;
        _report = report;
    }

    [HttpGet("employees/status")]
    public async Task<IActionResult> GetEmployeeStatus()
    {
        var result = await _admin.GetEmployeeStatusAsync();
        return Ok(result);
    }

    [HttpGet("employees")]
    public async Task<IActionResult> GetEmployees(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var result = await _admin.GetEmployeesAsync(page, pageSize);
        return Ok(result);
    }

    [HttpPost("employees")]
    public async Task<IActionResult> CreateEmployee([FromBody] CreateEmployeeRequest req)
    {
        var result = await _admin.CreateEmployeeAsync(req);
        return StatusCode(201, result);
    }

    [HttpDelete("employees/{id}")]
    public async Task<IActionResult> DeleteEmployee(int id)
    {
        await _admin.DeleteEmployeeAsync(id);
        return NoContent();
    }

    [HttpPost("shifts/{id}/force-close")]
    public async Task<IActionResult> ForceClose(int id, [FromBody] ForceCloseRequest req)
    {
        var adminId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var shift = await _shifts.ForceCloseAsync(id, adminId, req.Reason);
        return Ok(shift);
    }

    [HttpGet("shifts")]
    public async Task<IActionResult> GetShifts(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] DateTimeOffset? from = null,
        [FromQuery] DateTimeOffset? to = null)
    {
        var result = await _shifts.GetAllShiftsAsync(page, pageSize, from, to);
        return Ok(result);
    }

    [HttpGet("reports/export")]
    public async Task<IActionResult> Export(
        [FromQuery] DateTimeOffset? from = null,
        [FromQuery] DateTimeOffset? to = null)
    {
        var bytes = await _report.ExportShiftsCsvAsync(from, to);
        var fileName = $"shifts_{DateTime.UtcNow:yyyyMMdd}.csv";
        return File(bytes, "text/csv", fileName);
    }
}
