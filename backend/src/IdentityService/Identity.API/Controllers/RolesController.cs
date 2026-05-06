using Identity.Application.UseCases.Commands.AssignRole;
using Identity.Application.UseCases.Queries.GetRoles;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;

namespace Identity.API.Controllers;

/// <summary>
/// Role management endpoints — SRS Section 8.1
/// </summary>
[Route("api/v1/[controller]")]
[ApiController]
[Authorize(Roles = "SystemAdmin")]
public class RolesController : ControllerBase
{
    private readonly IMediator _mediator;

    public RolesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> GetRoles()
    {
        var result = await _mediator.Send(new GetRolesQuery());
        return Ok(result);
    }

    [HttpPost("assign")]
    public async Task<IActionResult> AssignRole([FromQuery] Guid userId, [FromQuery] string roleName)
    {
        var result = await _mediator.Send(new AssignRoleCommand(userId, roleName));
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }
}
