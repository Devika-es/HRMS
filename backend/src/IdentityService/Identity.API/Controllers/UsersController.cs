using Identity.Application.UseCases.Commands.ActivateUser;
using Identity.Application.UseCases.Queries.GetMe;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Security.Claims;
using System.Threading.Tasks;

namespace Identity.API.Controllers;

/// <summary>
/// User management endpoints — SRS Section 8.1
/// </summary>
[Route("api/v1/[controller]")]
[ApiController]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IMediator _mediator;

    public UsersController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetMe()
    {
        var email = User.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrEmpty(email)) return Unauthorized();

        var result = await _mediator.Send(new GetMeQuery(email));
        return Ok(result);
    }

    [Authorize(Roles = "SystemAdmin")]
    [HttpPatch("{id:guid}/activate")]
    public async Task<IActionResult> ActivateUser(Guid id, [FromQuery] bool activate)
    {
        var result = await _mediator.Send(new ActivateUserCommand(id, activate));
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }
}
