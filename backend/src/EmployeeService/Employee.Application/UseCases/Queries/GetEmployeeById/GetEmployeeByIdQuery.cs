using Employee.Application.DTOs;
using Employee.Application.Interfaces;
using HRMS.Shared.Responses;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Employee.Application.UseCases.Queries.GetEmployeeById;

public record GetEmployeeByIdQuery(Guid Id) : IRequest<Result<EmployeeDto>>;

public class GetEmployeeByIdQueryHandler : IRequestHandler<GetEmployeeByIdQuery, Result<EmployeeDto>>
{
    private readonly IEmployeeDbContext _context;

    public GetEmployeeByIdQueryHandler(IEmployeeDbContext context)
    {
        _context = context;
    }

    public async Task<Result<EmployeeDto>> Handle(GetEmployeeByIdQuery request, CancellationToken cancellationToken)
    {
        var emp = await _context.Employees
            .Include(e => e.ReportingManager)
            .Include(e => e.EmergencyContacts)
            .Include(e => e.EmploymentHistories)
            .Include(e => e.Documents)
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == request.Id || e.UserId == request.Id, cancellationToken);

        if (emp is null)
            return Result<EmployeeDto>.ReturnFailure("Employee not found.");

        return Result<EmployeeDto>.ReturnSuccess(MapToDto(emp));
    }

    public static EmployeeDto MapToDto(Employee.Domain.Entities.EmployeeProfile emp) => new()
    {
        Id = emp.Id,
        EmployeeCode = emp.EmployeeCode ?? string.Empty,
        FirstName = emp.FirstName ?? string.Empty,
        LastName = emp.LastName ?? string.Empty,
        DateOfBirth = emp.DateOfBirth,
        Gender = emp.Gender ?? string.Empty,
        Nationality = emp.Nationality,
        GovernmentIdType = emp.GovernmentIdType, // type only, not the encrypted value
        Phone = emp.Phone ?? string.Empty,
        Email = emp.Email ?? string.Empty,
        PersonalEmail = emp.PersonalEmail,
        Address = emp.Address,
        City = emp.City,
        State = emp.State,
        PinCode = emp.PinCode,
        Department = emp.Department ?? string.Empty,
        Designation = emp.Designation ?? string.Empty,
        Branch = emp.Branch ?? string.Empty,
        CostCenter = emp.CostCenter,
        EmploymentType = emp.EmploymentType ?? string.Empty,
        JoiningDate = emp.JoiningDate,
        ProbationEndDate = emp.ProbationEndDate,
        ConfirmationDate = emp.ConfirmationDate,
        LastWorkingDate = emp.LastWorkingDate,
        Status = emp.Status ?? string.Empty,
        ReportingManagerId = emp.ReportingManagerId,
        ReportingManagerName = emp.ReportingManager is not null
            ? $"{emp.ReportingManager.FirstName ?? string.Empty} {emp.ReportingManager.LastName ?? string.Empty}".Trim()
            : null,
        ReportingManagerCode = emp.ReportingManager?.EmployeeCode,
        ProfilePictureUrl = emp.ProfilePictureUrl,
        IsOnboardingComplete = emp.IsOnboardingComplete,
        IsOffboardingComplete = emp.IsOffboardingComplete,
        TerminationReason = emp.TerminationReason,
        CreatedAt = emp.CreatedAt,
        CreatedBy = emp.CreatedBy,
        UpdatedAt = emp.UpdatedAt,
        EmergencyContacts = (emp.EmergencyContacts ?? []).Select(c => new EmergencyContactDto
        {
            Id = c.Id,
            FullName = c.FullName ?? string.Empty,
            Relationship = c.Relationship ?? string.Empty,
            Phone = c.Phone ?? string.Empty,
            Email = c.Email,
            IsPrimary = c.IsPrimary
        }).ToList(),
        EmploymentHistories = (emp.EmploymentHistories ?? [])
            .OrderByDescending(h => h.EffectiveFrom)
            .Select(h => new EmploymentHistoryDto
            {
                Id = h.Id,
                Department = h.Department ?? string.Empty,
                Designation = h.Designation ?? string.Empty,
                Branch = h.Branch ?? string.Empty,
                EmploymentType = h.EmploymentType ?? string.Empty,
                EffectiveFrom = h.EffectiveFrom,
                EffectiveTo = h.EffectiveTo,
                Remarks = h.Remarks
            }).ToList(),
        Documents = (emp.Documents ?? [])
            .OrderByDescending(d => d.UploadedAt)
            .Select(d => new EmployeeDocumentDto
            {
                Id = d.Id,
                DocumentType = d.DocumentType ?? string.Empty,
                FileName = d.FileName ?? string.Empty,
                BlobUrl = d.BlobUrl ?? string.Empty,
                Version = d.Version,
                FileSizeBytes = d.FileSizeBytes,
                Description = d.Description,
                UploadedAt = d.UploadedAt,
                UploadedBy = d.UploadedBy
            }).ToList()
    };
}
