using HRMS.Shared.Responses;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;
using Workforce.Application.Interfaces;
using Workforce.Domain.Entities;

namespace Workforce.Application.UseCases.Shifts.Commands.CreateShift;

public class CreateShiftCommandHandler : IRequestHandler<CreateShiftCommand, Result<Guid>>
{
    private readonly IWorkforceDbContext _context;
    private readonly ICurrentUserService _currentUserService;

    public CreateShiftCommandHandler(IWorkforceDbContext context, ICurrentUserService currentUserService)
    {
        _context = context;
        _currentUserService = currentUserService;
    }

    public async Task<Result<Guid>> Handle(CreateShiftCommand request, CancellationToken cancellationToken)
    {
        var shift = new Shift
        {
            Name = request.Name,
            StartTime = request.StartTime,
            EndTime = request.EndTime,
            GracePeriodInMinutes = request.GracePeriodInMinutes,
            CreatedBy = _currentUserService.UserId // Populate audit field
        };

        _context.Shifts.Add(shift);
        await _context.SaveChangesAsync(cancellationToken);

        return Result<Guid>.ReturnSuccess(shift.Id, "Shift created successfully.");
    }
}
