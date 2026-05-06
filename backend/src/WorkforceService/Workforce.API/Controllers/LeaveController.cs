using MediatR;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using System.Threading.Tasks;
using System.Security.Claims;
using Workforce.Application.UseCases.Commands.ApplyLeave;
using Workforce.Application.UseCases.Leave.Commands.ApproveLeave;
using Workforce.Application.UseCases.Leave.Commands.CancelLeave;
using Workforce.Application.UseCases.Leave.Commands.RejectLeave;
using Workforce.Application.UseCases.Leave.Queries.GetLeaveRequests;
using Microsoft.AspNetCore.Authorization;

namespace Workforce.API.Controllers;

[Route("api/v1/[controller]")]
[ApiController]
[Authorize]
public class LeaveController : ControllerBase
{
    private readonly IMediator _mediator;

    public LeaveController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [HttpGet("requests")]
    public async Task<IActionResult> GetAll([FromQuery] Guid? employeeId = null, [FromQuery] string? status = null)
    {
        var roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
        var isAdmin = roles.Contains("SystemAdmin");
        var isManager = roles.Contains("Manager");
        var canSeeAll = isAdmin || isManager;

        var result = await _mediator.Send(new GetLeaveRequestsQuery(employeeId, canSeeAll, status));
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }

    [HttpPost("apply")]
    public async Task<IActionResult> Apply([FromBody] ApplyLeaveCommand command)
    {
        var role = User.FindFirstValue(ClaimTypes.Role);
        command.ApplicantRole = role;
        var result = await _mediator.Send(command);
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }

    [HttpPatch("requests/{id:guid}/approve")]
    [Authorize(Roles = "Manager,SystemAdmin")]
    public async Task<IActionResult> Approve(Guid id)
    {
        var roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
        var result = await _mediator.Send(new ApproveLeaveCommand(id, roles));
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }

    [HttpPatch("requests/{id:guid}/reject")]
    [Authorize(Roles = "Manager,SystemAdmin")]
    public async Task<IActionResult> Reject(Guid id, [FromBody] RejectLeaveRequest body)
    {
        var roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToList();
        var result = await _mediator.Send(new RejectLeaveCommand(id, body?.Reason ?? string.Empty, roles));
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }

    [HttpPatch("requests/{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id)
    {
        var result = await _mediator.Send(new CancelLeaveCommand(id));
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }
}

public class RejectLeaveRequest
{
    public string Reason { get; set; } = string.Empty;
}
