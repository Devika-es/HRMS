using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Talent.Application.UseCases.Candidates.Commands.SubmitApplication;
using Talent.Application.UseCases.Candidates.Commands.UpdateCandidateStage;
using Talent.Application.UseCases.Candidates.Queries.GetMyApplications;
using Talent.Application.UseCases.JobPostings.Commands.CreateJobPosting;
using Talent.Application.UseCases.JobPostings.Queries.GetCandidatePipeline;
using Talent.Application.UseCases.JobPostings.Queries.GetJobs;
using Talent.Application.UseCases.Requisitions.Commands.ApproveRequisition;
using Talent.Application.UseCases.Requisitions.Commands.CreateJobRequisition;
using Talent.Application.UseCases.Requisitions.Queries.GetRequisitionById;
using Talent.Application.UseCases.Requisitions.Queries.GetRequisitions;
using System.Security.Claims;

namespace Talent.API.Controllers;

/// <summary>Job Requisitions, Postings and Candidate Applications</summary>
[ApiController]
[Route("api/v1/recruitment")]
[Authorize]
[Tags("Jobs & Applications")]
public class JobsController : ControllerBase
{
    private readonly IMediator _mediator;
    public JobsController(IMediator mediator) => _mediator = mediator;

    /// <summary>List all job requisitions — HRManager / Manager token</summary>
    [HttpGet("requisitions")]
    [Authorize(Roles = "Manager,RecruitmentManager,SystemAdmin")]
    public async Task<IActionResult> GetRequisitions()
        => Ok(await _mediator.Send(new GetRequisitionsQuery()));

    /// <summary>Get a single requisition — HRManager token</summary>
    [HttpGet("requisitions/{id:guid}")]
    [Authorize(Roles = "Manager,RecruitmentManager,SystemAdmin")]
    [ApiExplorerSettings(IgnoreApi = true)]
    public async Task<IActionResult> GetRequisition(Guid id)
    {
        var result = await _mediator.Send(new GetRequisitionByIdQuery(id));
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Create headcount requisition — Manager / HRManager token</summary>
    [HttpPost("requisitions")]
    [Authorize(Roles = "Manager,RecruitmentManager,SystemAdmin")]
    public async Task<IActionResult> CreateRequisition([FromBody] CreateJobRequisitionCommand command)
        => Ok(await _mediator.Send(command));

    /// <summary>Approve or reject requisition — SystemAdmin only</summary>
    [HttpPatch("requisitions/{id:guid}/approve")]
    [Authorize(Roles = "SystemAdmin")]
    public async Task<IActionResult> ApproveRequisition(Guid id, [FromBody] ApproveRequisitionRequest request)
        => Ok(await _mediator.Send(new ApproveRequisitionCommand(id, request.Approve, request.Reason)));

    /// <summary>List all open job postings — no token needed (public)</summary>
    [HttpGet("jobs")]
    [AllowAnonymous]
    public async Task<IActionResult> GetJobs()
        => Ok(await _mediator.Send(new GetJobsQuery()));

    /// <summary>Create and publish a job posting — RecruitmentManager token</summary>
    [HttpPost("jobs")]
    [Authorize(Roles = "RecruitmentManager,Manager,SystemAdmin")]
    public async Task<IActionResult> CreateJob([FromBody] CreateJobPostingCommand command)
        => Ok(await _mediator.Send(command));

    /// <summary>Get candidate pipeline for a job — RecruitmentManager token</summary>
    [HttpGet("jobs/{id:guid}/pipeline")]
    [Authorize(Roles = "RecruitmentManager,Manager,SystemAdmin")]
    [ApiExplorerSettings(IgnoreApi = true)]
    public async Task<IActionResult> GetPipeline(Guid id)
        => Ok(await _mediator.Send(new GetCandidatePipelineQuery(id)));

    /// <summary>Submit a job application — no token needed (public)</summary>
    [HttpPost("candidates/apply")]
    [AllowAnonymous]
    public async Task<IActionResult> Apply([FromBody] SubmitApplicationCommand command)
        => Ok(await _mediator.Send(command));

    /// <summary>Current candidate's applications by logged-in email.</summary>
    [HttpGet("candidates/me")]
    [Authorize]
    public async Task<IActionResult> MyApplications()
    {
        var email = User.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrWhiteSpace(email)) return Unauthorized();
        return Ok(await _mediator.Send(new GetMyApplicationsQuery(email)));
    }

    /// <summary>Move candidate to next pipeline stage — RecruitmentManager token</summary>
    [HttpPatch("candidates/{id:guid}/stage")]
    [Authorize(Roles = "RecruitmentManager,Manager,SystemAdmin")]
    public async Task<IActionResult> UpdateStage(Guid id, [FromBody] UpdateCandidateStageCommand command)
    {
        if (id != command.CandidateId) return BadRequest("ID mismatch.");
        return Ok(await _mediator.Send(command));
    }
}

public record ApproveRequisitionRequest(bool Approve, string? Reason);
