using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;
using Workforce.Application.UseCases.Attendance.Commands.PunchIn;
using Workforce.Application.UseCases.Attendance.Commands.PunchOut;
using Workforce.Application.UseCases.Attendance.Queries.GetMyAttendance;

namespace Workforce.API.Controllers;

[Route("api/v1/[controller]")]
[ApiController]
[Authorize]
public class AttendanceController : ControllerBase
{
    private readonly IMediator _mediator;

    public AttendanceController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>GET /api/v1/Attendance/my?month=4&amp;year=2026 — returns the current user's attendance records for the given month</summary>
    [HttpGet("my")]
    public async Task<IActionResult> GetMyAttendance([FromQuery] int month, [FromQuery] int year)
    {
        if (month < 1 || month > 12 || year < 2000)
            return BadRequest(new { message = "Invalid month or year." });

        var result = await _mediator.Send(new GetMyAttendanceQuery(month, year));
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }

    [HttpPost("punch-in")]
    public async Task<IActionResult> PunchIn()
    {
        var result = await _mediator.Send(new PunchInCommand());
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }

    [HttpPost("punch-out")]
    public async Task<IActionResult> PunchOut()
    {
        var result = await _mediator.Send(new PunchOutCommand());
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }
}
