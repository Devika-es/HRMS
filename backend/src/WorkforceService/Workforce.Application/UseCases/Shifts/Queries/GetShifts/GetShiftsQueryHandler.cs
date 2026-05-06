using HRMS.Shared.Responses;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Workforce.Application.Interfaces;
using Workforce.Domain.Entities;

namespace Workforce.Application.UseCases.Shifts.Queries.GetShifts;

public class GetShiftsQueryHandler : IRequestHandler<GetShiftsQuery, Result<List<Shift>>>
{
    private readonly IWorkforceDbContext _context;

    public GetShiftsQueryHandler(IWorkforceDbContext context)
    {
        _context = context;
    }

    public async Task<Result<List<Shift>>> Handle(GetShiftsQuery request, CancellationToken cancellationToken)
    {
        var shifts = await _context.Shifts.ToListAsync(cancellationToken);
        return Result<List<Shift>>.ReturnSuccess(shifts);
    }
}
