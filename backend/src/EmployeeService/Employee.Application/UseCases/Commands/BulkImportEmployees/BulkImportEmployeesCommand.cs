using Employee.Application.Interfaces;
using Employee.Domain.Entities;
using HRMS.Shared.Responses;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Employee.Application.UseCases.Commands.BulkImportEmployees;

/// <summary>
/// Bulk employee import per SRS FR-EMP-08.
/// Accepts a pre-parsed list of rows from Excel/CSV; returns success/error per row.
/// </summary>
public class BulkImportRow
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Designation { get; set; } = string.Empty;
    public string Branch { get; set; } = string.Empty;
    public string EmploymentType { get; set; } = string.Empty;
    public string Gender { get; set; } = string.Empty;
    public DateTime JoiningDate { get; set; }
    public string? CostCenter { get; set; }
    public string? ReportingManagerEmail { get; set; }
}

public class BulkImportResult
{
    public int TotalRows { get; set; }
    public int SuccessCount { get; set; }
    public int ErrorCount { get; set; }
    public List<BulkImportRowError> Errors { get; set; } = new();
}

public class BulkImportRowError
{
    public int RowNumber { get; set; }
    public string Email { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
}

public record BulkImportEmployeesCommand(List<BulkImportRow> Rows) : IRequest<Result<BulkImportResult>>;

public class BulkImportEmployeesCommandHandler : IRequestHandler<BulkImportEmployeesCommand, Result<BulkImportResult>>
{
    private readonly IEmployeeDbContext _context;

    public BulkImportEmployeesCommandHandler(IEmployeeDbContext context)
    {
        _context = context;
    }

    public async Task<Result<BulkImportResult>> Handle(BulkImportEmployeesCommand request, CancellationToken cancellationToken)
    {
        var result = new BulkImportResult { TotalRows = request.Rows.Count };

        // Pre-load all existing emails for fast duplicate check
        var existingEmails = await _context.Employees
            .Select(e => e.Email.ToLower())
            .ToHashSetAsync(cancellationToken);

        // Pre-load manager lookup by email
        var managerMap = await _context.Employees
            .ToDictionaryAsync(e => e.Email.ToLower(), e => e.Id, cancellationToken);

        var countThisYear = await _context.Employees
            .CountAsync(e => e.CreatedAt.Year == DateTime.UtcNow.Year, cancellationToken);

        int rowNum = 0;
        foreach (var row in request.Rows)
        {
            rowNum++;

            // Validate required fields
            if (string.IsNullOrWhiteSpace(row.Email))
            {
                result.Errors.Add(new() { RowNumber = rowNum, Email = "-", ErrorMessage = "Email is required." });
                result.ErrorCount++;
                continue;
            }

            if (existingEmails.Contains(row.Email.ToLower()))
            {
                result.Errors.Add(new() { RowNumber = rowNum, Email = row.Email, ErrorMessage = "Duplicate email." });
                result.ErrorCount++;
                continue;
            }

            if (string.IsNullOrWhiteSpace(row.FirstName) || string.IsNullOrWhiteSpace(row.LastName))
            {
                result.Errors.Add(new() { RowNumber = rowNum, Email = row.Email, ErrorMessage = "First name and last name are required." });
                result.ErrorCount++;
                continue;
            }

            countThisYear++;
            var code = $"EMP-{DateTime.UtcNow.Year}-{countThisYear:D4}";

            Guid? managerId = null;
            if (!string.IsNullOrWhiteSpace(row.ReportingManagerEmail)
                && managerMap.TryGetValue(row.ReportingManagerEmail.ToLower(), out var mgrId))
                managerId = mgrId;

            var emp = new EmployeeProfile
            {
                EmployeeCode = code,
                FirstName = row.FirstName,
                LastName = row.LastName,
                Email = row.Email,
                Phone = row.Phone,
                Department = row.Department,
                Designation = row.Designation,
                Branch = row.Branch,
                CostCenter = row.CostCenter,
                EmploymentType = row.EmploymentType,
                Gender = row.Gender,
                JoiningDate = row.JoiningDate,
                ReportingManagerId = managerId,
                Status = EmployeeStatus.Active
            };

            _context.Employees.Add(emp);
            existingEmails.Add(row.Email.ToLower());
            managerMap[emp.Email.ToLower()] = emp.Id;
            result.SuccessCount++;
        }

        await _context.SaveChangesAsync(cancellationToken);

        return Result<BulkImportResult>.ReturnSuccess(result,
            $"Import complete. {result.SuccessCount} imported, {result.ErrorCount} errors.");
    }
}
