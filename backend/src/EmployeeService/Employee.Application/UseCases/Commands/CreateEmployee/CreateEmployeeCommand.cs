using Employee.Application.Interfaces;
using Employee.Domain.Entities;
using HRMS.Messaging.Events;
using HRMS.Shared.Responses;
using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Employee.Application.UseCases.Commands.CreateEmployee;

public record CreateEmployeeCommand(
    string FirstName,
    string LastName,
    string Email,
    string Phone,
    string Department,
    string Designation,
    string Branch,
    string EmploymentType,
    string Gender,
    DateTime JoiningDate,
    DateTime? DateOfBirth,
    DateTime? ProbationEndDate,
    Guid? ReportingManagerId,
    string? CostCenter,
    string? Address,
    string? City,
    string? State,
    string? PinCode,
    string? Nationality,
    string? PersonalEmail,
    string? GovernmentId,
    string? GovernmentIdType,
    string? SourceType = EmployeeSourceType.DirectHire,
    Guid? UserId = null) : IRequest<Result<CreateEmployeeResponse>>;

public record CreateEmployeeResponse(Guid Id, string EmployeeCode, string SuggestedWorkEmail);

public class CreateEmployeeCommandHandler : IRequestHandler<CreateEmployeeCommand, Result<CreateEmployeeResponse>>
{
    private readonly IEmployeeDbContext _context;
    private readonly IPublishEndpoint _publishEndpoint;

    // Well-known root System Admin ID seeded by migration
    private static readonly Guid RootManagerId = new("00000000-0000-0000-0000-000000000001");

    public CreateEmployeeCommandHandler(IEmployeeDbContext context, IPublishEndpoint publishEndpoint)
    {
        _context = context;
        _publishEndpoint = publishEndpoint;
    }

    public async Task<Result<CreateEmployeeResponse>> Handle(CreateEmployeeCommand request, CancellationToken cancellationToken)
    {
        if (string.Equals(request.SourceType, "Candidate", StringComparison.OrdinalIgnoreCase))
            return Result<CreateEmployeeResponse>.ReturnFailure("Candidates can only be converted to employees through the Hired stage.");

        var emailExists = await _context.Employees
            .AnyAsync(e => e.Email == request.Email, cancellationToken);
        if (emailExists)
            return Result<CreateEmployeeResponse>.ReturnFailure("An employee with this email already exists.");

        if (request.UserId.HasValue)
        {
            var userExists = await _context.Employees
                .AnyAsync(e => e.UserId == request.UserId.Value, cancellationToken);
            if (userExists)
                return Result<CreateEmployeeResponse>.ReturnFailure("An employee profile already exists for this user.");
        }

        // ── Resolve reporting manager ────────────────────────────────────────
        Guid resolvedManagerId;

        if (request.ReportingManagerId.HasValue)
        {
            // Validate the explicitly provided manager exists
            var managerExists = await _context.Employees
                .AnyAsync(e => e.Id == request.ReportingManagerId.Value, cancellationToken);
            if (!managerExists)
                return Result<CreateEmployeeResponse>.ReturnFailure("Reporting manager not found.");
            resolvedManagerId = request.ReportingManagerId.Value;
        }
        else
        {
            // Auto-assign based on designation/department hierarchy:
            // 1. Look for a Manager in the same department
            // 2. Fall back to HR Manager
            // 3. Fall back to the seeded root System Admin
            resolvedManagerId = await ResolveDefaultManagerAsync(request.Department, request.Designation, cancellationToken);
        }

        var countThisYear = await _context.Employees
            .CountAsync(e => e.CreatedAt.Year == DateTime.UtcNow.Year, cancellationToken);
        var employeeCode = $"EMP-{DateTime.UtcNow.Year}-{(countThisYear + 1):D4}";

        var suggestedEmail = $"{request.FirstName.ToLower().Trim()}.{request.LastName.ToLower().Trim()}@company.com";

        var employee = new EmployeeProfile
        {
            EmployeeCode = employeeCode,
            UserId = request.UserId,
            SourceType = string.IsNullOrWhiteSpace(request.SourceType) ? EmployeeSourceType.DirectHire : request.SourceType,
            FirstName = request.FirstName,
            LastName = request.LastName,
            Email = request.Email,
            Phone = request.Phone,
            Department = request.Department,
            Designation = request.Designation,
            Branch = request.Branch,
            CostCenter = request.CostCenter,
            EmploymentType = request.EmploymentType,
            Gender = request.Gender,
            DateOfBirth = request.DateOfBirth,
            JoiningDate = request.JoiningDate,
            ProbationEndDate = request.ProbationEndDate,
            ReportingManagerId = resolvedManagerId,
            Address = request.Address,
            City = request.City,
            State = request.State,
            PinCode = request.PinCode,
            Nationality = request.Nationality,
            PersonalEmail = request.PersonalEmail,
            GovernmentId = request.GovernmentId,
            GovernmentIdType = request.GovernmentIdType,
            Status = request.ProbationEndDate.HasValue ? EmployeeStatus.Probation : EmployeeStatus.Active
        };

        _context.Employees.Add(employee);
        await _context.SaveChangesAsync(cancellationToken);

        // Notify Workforce (create leave balances) and Payroll (create salary slot)
        await _publishEndpoint.Publish(
            new EmployeeCreatedEvent(employee.Id, employeeCode, request.FirstName, request.LastName, request.Email, request.Department),
            cancellationToken);

        return Result<CreateEmployeeResponse>.ReturnSuccess(
            new CreateEmployeeResponse(employee.Id, employeeCode, suggestedEmail),
            $"Employee created with code {employeeCode}.");
    }

    /// <summary>
    /// Hierarchy-based default manager resolution:
    ///   1. Manager/Team Lead in the same department
    ///   2. HR Manager (any department)
    ///   3. Seeded root System Admin (guaranteed to exist after migration)
    /// </summary>
    private async Task<Guid> ResolveDefaultManagerAsync(
        string department,
        string designation,
        CancellationToken cancellationToken)
    {
        var seniorDesignations = new[] { "Manager", "Team Lead", "Senior Manager", "Director", "VP", "Head" };

        // 1. Department manager
        var deptManager = await _context.Employees
            .Where(e =>
                !e.IsDeleted &&
                e.Department == department &&
                seniorDesignations.Any(d => e.Designation.Contains(d)))
            .OrderBy(e => e.JoiningDate)
            .Select(e => (Guid?)e.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (deptManager.HasValue) return deptManager.Value;

        // 2. HR Manager (any department)
        var hrManager = await _context.Employees
            .Where(e =>
                !e.IsDeleted &&
                (e.Designation.Contains("HR Manager") || e.Designation.Contains("Human Resources Manager")))
            .OrderBy(e => e.JoiningDate)
            .Select(e => (Guid?)e.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (hrManager.HasValue) return hrManager.Value;

        // 3. Root System Admin (always exists after migration)
        return RootManagerId;
    }
}
