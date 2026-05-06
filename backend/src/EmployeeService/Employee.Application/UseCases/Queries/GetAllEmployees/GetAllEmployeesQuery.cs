using Employee.Application.DTOs;
using Employee.Application.Interfaces;
using HRMS.Shared.Responses;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Employee.Application.UseCases.Queries.GetAllEmployees;

public record GetAllEmployeesQuery(
    string? Department = null,
    string? Branch = null,
    string? Status = null,
    string? EmploymentType = null,
    string? Search = null,
    int Page = 1,
    int PageSize = 20) : IRequest<Result<PagedResult<EmployeeListDto>>>;

public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (TotalCount + PageSize - 1) / PageSize;
}

public class GetAllEmployeesQueryHandler : IRequestHandler<GetAllEmployeesQuery, Result<PagedResult<EmployeeListDto>>>
{
    private readonly IEmployeeDbContext _context;

    public GetAllEmployeesQueryHandler(IEmployeeDbContext context)
    {
        _context = context;
    }

    public async Task<Result<PagedResult<EmployeeListDto>>> Handle(GetAllEmployeesQuery request, CancellationToken cancellationToken)
    {
        var query = _context.Employees
            .Include(e => e.ReportingManager)
            .AsNoTracking()
            .AsQueryable();

        // Filters
        if (!string.IsNullOrWhiteSpace(request.Department))
            query = query.Where(e => e.Department == request.Department);

        if (!string.IsNullOrWhiteSpace(request.Branch))
            query = query.Where(e => e.Branch == request.Branch);

        if (!string.IsNullOrWhiteSpace(request.Status))
            query = query.Where(e => e.Status == request.Status);

        if (!string.IsNullOrWhiteSpace(request.EmploymentType))
            query = query.Where(e => e.EmploymentType == request.EmploymentType);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.ToLower();
            query = query.Where(e =>
                (e.FirstName ?? string.Empty).ToLower().Contains(search) ||
                (e.LastName ?? string.Empty).ToLower().Contains(search) ||
                (e.Email ?? string.Empty).ToLower().Contains(search) ||
                (e.EmployeeCode ?? string.Empty).ToLower().Contains(search));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(e => e.FirstName)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(e => new EmployeeListDto
            {
                Id = e.Id,
                EmployeeCode = e.EmployeeCode ?? string.Empty,
                FullName = ((e.FirstName ?? string.Empty) + " " + (e.LastName ?? string.Empty)).Trim(),
                Email = e.Email ?? string.Empty,
                Phone = e.Phone ?? string.Empty,
                Department = e.Department ?? string.Empty,
                Designation = e.Designation ?? string.Empty,
                Branch = e.Branch ?? string.Empty,
                EmploymentType = e.EmploymentType ?? string.Empty,
                Status = e.Status ?? string.Empty,
                JoiningDate = e.JoiningDate,
                ProfilePictureUrl = e.ProfilePictureUrl,
                ReportingManagerName = e.ReportingManager != null
                    ? ((e.ReportingManager.FirstName ?? string.Empty) + " " + (e.ReportingManager.LastName ?? string.Empty)).Trim()
                    : null,
                ReportingManagerCode = e.ReportingManager != null
                    ? e.ReportingManager.EmployeeCode
                    : null,
                IsOrgRoot = e.ReportingManagerId == e.Id
            })
            .ToListAsync(cancellationToken);

        return Result<PagedResult<EmployeeListDto>>.ReturnSuccess(new PagedResult<EmployeeListDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = request.Page,
            PageSize = request.PageSize
        });
    }
}
