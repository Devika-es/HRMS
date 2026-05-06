using Employee.Application.DTOs;
using Employee.Application.Interfaces;
using HRMS.Shared.Responses;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Employee.Application.UseCases.Queries.GetOrgChart;

public record GetOrgChartQuery : IRequest<Result<List<OrgChartNodeDto>>>;

public class GetOrgChartQueryHandler : IRequestHandler<GetOrgChartQuery, Result<List<OrgChartNodeDto>>>
{
    private readonly IEmployeeDbContext _context;

    public GetOrgChartQueryHandler(IEmployeeDbContext context)
    {
        _context = context;
    }

    public async Task<Result<List<OrgChartNodeDto>>> Handle(GetOrgChartQuery request, CancellationToken cancellationToken)
    {
        // Fetch all active employees with their manager relationship
        var employees = await _context.Employees
            .AsNoTracking()
            .Select(e => new OrgChartNodeDto
            {
                Id = e.Id,
                EmployeeCode = e.EmployeeCode,
                FullName = e.FirstName + " " + e.LastName,
                Designation = e.Designation,
                Department = e.Department,
                ProfilePictureUrl = e.ProfilePictureUrl,
                ReportingManagerId = e.ReportingManagerId
            })
            .ToListAsync(cancellationToken);

        return Result<List<OrgChartNodeDto>>.ReturnSuccess(employees);
    }
}
