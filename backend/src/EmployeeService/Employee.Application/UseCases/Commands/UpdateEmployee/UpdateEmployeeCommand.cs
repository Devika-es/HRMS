using Employee.Application.Interfaces;
using Employee.Domain.Entities;
using HRMS.Shared.Responses;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Employee.Application.UseCases.Commands.UpdateEmployee;

/// <summary>
/// Full update of an employee record per SRS FR-EMP-03.
/// FR-EMP-09: when dept/designation/branch changes, effective date tracked in EmploymentHistory.
/// </summary>
public record UpdateEmployeeCommand(
    Guid Id,
    string FirstName,
    string LastName,
    string Phone,
    string? PersonalEmail,
    string? Address,
    string? City,
    string? State,
    string? PinCode,
    string Gender,
    DateTime? DateOfBirth,
    string? Nationality,
    string Department,
    string Designation,
    string Branch,
    string? CostCenter,
    string EmploymentType,
    DateTime? ProbationEndDate,
    DateTime? ConfirmationDate,
    Guid? ReportingManagerId,
    string? GovernmentId,
    string? GovernmentIdType) : IRequest<Result<bool>>;

public class UpdateEmployeeCommandHandler : IRequestHandler<UpdateEmployeeCommand, Result<bool>>
{
    private readonly IEmployeeDbContext _context;

    public UpdateEmployeeCommandHandler(IEmployeeDbContext context)
    {
        _context = context;
    }

    public async Task<Result<bool>> Handle(UpdateEmployeeCommand request, CancellationToken cancellationToken)
    {
        var emp = await _context.Employees
            .FirstOrDefaultAsync(e => e.Id == request.Id, cancellationToken);

        if (emp is null)
            return Result<bool>.ReturnFailure("Employee not found.");

        // FR-EMP-09: Track effective date when dept/designation/branch changes
        bool roleChanged = emp.Department != request.Department
            || emp.Designation != request.Designation
            || emp.Branch != request.Branch
            || emp.EmploymentType != request.EmploymentType;

        if (roleChanged)
        {
            _context.EmploymentHistories.Add(new EmploymentHistory
            {
                EmployeeId = emp.Id,
                Department = emp.Department,
                Designation = emp.Designation,
                Branch = emp.Branch,
                EmploymentType = emp.EmploymentType,
                EffectiveFrom = emp.JoiningDate,
                EffectiveTo = DateTime.UtcNow,
                Remarks = "Superseded — role/department reassigned"
            });
        }

        // Apply updates — FR-EMP-03
        emp.FirstName = request.FirstName;
        emp.LastName = request.LastName;
        emp.Phone = request.Phone;
        emp.PersonalEmail = request.PersonalEmail;
        emp.Address = request.Address;
        emp.City = request.City;
        emp.State = request.State;
        emp.PinCode = request.PinCode;
        emp.Gender = request.Gender;
        emp.DateOfBirth = request.DateOfBirth;
        emp.Nationality = request.Nationality;
        emp.Department = request.Department;
        emp.Designation = request.Designation;
        emp.Branch = request.Branch;
        emp.CostCenter = request.CostCenter;
        emp.EmploymentType = request.EmploymentType;
        emp.ProbationEndDate = request.ProbationEndDate;
        emp.ConfirmationDate = request.ConfirmationDate;
        emp.ReportingManagerId = request.ReportingManagerId;

        if (!string.IsNullOrWhiteSpace(request.GovernmentId))
        {
            emp.GovernmentId = request.GovernmentId;
            emp.GovernmentIdType = request.GovernmentIdType;
        }

        await _context.SaveChangesAsync(cancellationToken);
        return Result<bool>.ReturnSuccess(true, "Employee updated successfully.");
    }
}
