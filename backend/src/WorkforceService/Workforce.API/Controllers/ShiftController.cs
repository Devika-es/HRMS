using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using Workforce.Application.UseCases.Shifts.Commands.CreateShift;
using Workforce.Application.UseCases.Shifts.Queries.GetShifts;

namespace Workforce.API.Controllers;

[Route("api/v1/[controller]")]
[ApiController]
[Authorize]
public class ShiftController : ControllerBase
{
    private readonly IMediator _mediator;

    public ShiftController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<IActionResult> GetShifts()
    {
        var result = await _mediator.Send(new GetShiftsQuery());
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = "Manager,SystemAdmin")]
    public async Task<IActionResult> CreateShift([FromBody] CreateShiftCommand command)
    {
        var result = await _mediator.Send(command);
        if (result.Success) return Ok(result);
        return BadRequest(result);
    }
}
