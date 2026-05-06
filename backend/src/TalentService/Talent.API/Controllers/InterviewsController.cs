using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Talent.Application.UseCases.Candidates.Commands.ScheduleInterview;
using Talent.Application.UseCases.Candidates.Commands.SubmitScorecard;

namespace Talent.API.Controllers;

/// <summary>Interview scheduling and scorecards</summary>
[ApiController]
[Route("api/v1/recruitment")]
[Authorize]
[Tags("Interviews")]
public class InterviewsController : ControllerBase
{
    private readonly IMediator _mediator;
    public InterviewsController(IMediator mediator) => _mediator = mediator;

    /// <summary>Schedule an interview — RecruitmentManager token</summary>
    [HttpPost("interviews")]
    [Authorize(Roles = "RecruitmentManager,Manager,SystemAdmin")]
    public async Task<IActionResult> ScheduleInterview([FromBody] ScheduleInterviewCommand command)
        => Ok(await _mediator.Send(command));

    /// <summary>Submit interview scorecard — Manager / RecruitmentManager token</summary>
    [HttpPost("interviews/{id:guid}/scorecard")]
    [Authorize(Roles = "RecruitmentManager,Manager,SystemAdmin")]
    public async Task<IActionResult> SubmitScorecard(Guid id, [FromBody] SubmitScorecardCommand command)
    {
        if (id != command.InterviewId) return BadRequest("ID mismatch.");
        return Ok(await _mediator.Send(command));
    }
}
