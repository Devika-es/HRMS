using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Talent.Application.UseCases.Offers.Commands.ApproveOffer;
using Talent.Application.UseCases.Offers.Commands.CreateOffer;
using Talent.Application.UseCases.Offers.Commands.HandleDocuSignWebhook;
using Talent.Application.UseCases.Offers.Commands.RespondToOffer;
using Talent.Application.UseCases.Offers.Queries.GetOfferById;

namespace Talent.API.Controllers;

/// <summary>Offer letter generation, approval and signing</summary>
[ApiController]
[Route("api/v1/recruitment")]
[Authorize]
[Tags("Offers")]
public class OffersController : ControllerBase
{
    private readonly IMediator _mediator;
    public OffersController(IMediator mediator) => _mediator = mediator;

    /// <summary>Get offer details — RecruitmentManager token</summary>
    [HttpGet("offers/{id:guid}")]
    [Authorize(Roles = "RecruitmentManager,Manager,SystemAdmin")]
    [ApiExplorerSettings(IgnoreApi = true)]
    public async Task<IActionResult> GetOffer(Guid id)
    {
        var result = await _mediator.Send(new GetOfferByIdQuery(id));
        return result is null ? NotFound() : Ok(result);
    }

    /// <summary>Create offer letter for selected candidate — RecruitmentManager token</summary>
    [HttpPost("offers")]
    [Authorize(Roles = "RecruitmentManager,Manager,SystemAdmin")]
    public async Task<IActionResult> CreateOffer([FromBody] CreateOfferCommand command)
        => Ok(await _mediator.Send(command));

    /// <summary>Approve offer letter — HRManager token</summary>
    [HttpPatch("offers/{id:guid}/approve")]
    [Authorize(Roles = "Manager,SystemAdmin")]
    public async Task<IActionResult> ApproveOffer(Guid id)
        => Ok(await _mediator.Send(new ApproveOfferCommand(id)));

    /// <summary>Candidate accepts or declines an extended offer.</summary>
    [HttpPatch("offers/{id:guid}/respond")]
    [Authorize]
    public async Task<IActionResult> RespondToOffer(Guid id, [FromBody] OfferResponseRequest request)
        => Ok(await _mediator.Send(new RespondToOfferCommand(id, request.Accept)));

    /// <summary>DocuSign webhook for candidate signature — no token (external callback)</summary>
    [HttpPost("offers/webhook")]
    [AllowAnonymous]
    [ApiExplorerSettings(IgnoreApi = true)]
    public async Task<IActionResult> DocuSignWebhook([FromBody] DocuSignWebhookRequest request)
        => Ok(await _mediator.Send(new HandleDocuSignWebhookCommand(request.EnvelopeId, request.Status)));
}

public record DocuSignWebhookRequest(string EnvelopeId, string Status);
public record OfferResponseRequest(bool Accept);
