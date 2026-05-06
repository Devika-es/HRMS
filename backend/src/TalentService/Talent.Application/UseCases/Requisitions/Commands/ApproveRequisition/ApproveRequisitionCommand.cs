using Talent.Application.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Talent.Application.Interfaces;
using Talent.Domain.Entities;

namespace Talent.Application.UseCases.Requisitions.Commands.ApproveRequisition;

public record ApproveRequisitionCommand(Guid Id, bool Approve, string? Reason) : IRequest<ActionResponse>;

public class ApproveRequisitionCommandHandler : IRequestHandler<ApproveRequisitionCommand, ActionResponse>
{
    private readonly ITalentDbContext _context;
    public ApproveRequisitionCommandHandler(ITalentDbContext context) => _context = context;

    public async Task<ActionResponse> Handle(ApproveRequisitionCommand request, CancellationToken cancellationToken)
    {
        var req = await _context.JobRequisitions.FindAsync([request.Id], cancellationToken);
        if (req is null) return new ActionResponse(false, "Requisition not found.");

        req.Status = request.Approve ? RequisitionStatus.Approved : RequisitionStatus.Rejected;
        req.OpenedAt = request.Approve ? DateTime.UtcNow : null;
        await _context.SaveChangesAsync(cancellationToken);

        return new ActionResponse(true, $"Requisition '{req.Title}' has been {(request.Approve ? "approved" : "rejected")}.");
    }
}

