using MediatR;
using Talent.Application.Interfaces;
using Talent.Domain.Entities;

namespace Talent.Application.UseCases.Requisitions.Commands.CreateJobRequisition;

public record CreateJobRequisitionCommand(
    string Title,
    Guid DepartmentId,
    Guid ReportingManagerId,
    decimal CTCRangeLow,
    decimal CTCRangeHigh,
    int HeadCount,
    string? Description
) : IRequest<RequisitionCreatedResponse>;

public record RequisitionCreatedResponse(Guid RequisitionId, string Title, string Status);

public class CreateJobRequisitionCommandHandler : IRequestHandler<CreateJobRequisitionCommand, RequisitionCreatedResponse>
{
    private readonly ITalentDbContext _context;
    public CreateJobRequisitionCommandHandler(ITalentDbContext context) => _context = context;

    public async Task<RequisitionCreatedResponse> Handle(CreateJobRequisitionCommand request, CancellationToken cancellationToken)
    {
        var requisition = new JobRequisition
        {
            Title = request.Title,
            DepartmentId = request.DepartmentId,
            ReportingManagerId = request.ReportingManagerId,
            CTCRangeLow = request.CTCRangeLow,
            CTCRangeHigh = request.CTCRangeHigh,
            HeadCount = request.HeadCount,
            Description = request.Description
        };

        _context.JobRequisitions.Add(requisition);
        await _context.SaveChangesAsync(cancellationToken);

        return new RequisitionCreatedResponse(requisition.Id, requisition.Title, requisition.Status.ToString());
    }
}
