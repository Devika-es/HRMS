using Employee.Application.DTOs;
using Employee.Application.UseCases.Commands.BulkImportEmployees;
using Employee.Application.UseCases.Commands.CreateEmployee;
using Employee.Application.UseCases.Commands.DeleteEmployee;
using Employee.Application.UseCases.Commands.ManageEmergencyContacts;
using Employee.Application.UseCases.Commands.UpdateEmployee;
using Employee.Application.UseCases.Commands.UpdateEmployeeStatus;
using Employee.Application.UseCases.Commands.UploadDocument;
using Employee.Application.UseCases.Queries.GetAllEmployees;
using Employee.Application.UseCases.Queries.GetEmployeeById;
using Employee.Application.UseCases.Queries.GetEmployeeDocuments;
using Employee.Application.UseCases.Queries.GetOrgChart;
using Employee.Infrastructure.Persistence;
using HRMS.Shared.Responses;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace Employee.API.Controllers;

/// <summary>
/// Employee Master — SRS Section 8.2
/// </summary>
[Route("api/v1/employees")]
[ApiController]
[Authorize]
[Tags("Employee Master")]
public class EmployeesController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly EmployeeDbContext _employeeDb;
    private readonly ILogger<EmployeesController> _logger;

    public EmployeesController(
        IMediator mediator,
        EmployeeDbContext employeeDb,
        ILogger<EmployeesController> logger)
    {
        _mediator = mediator;
        _employeeDb = employeeDb;
        _logger = logger;
    }

    // ── POST /api/employees ──────────────────────────────────────────────────
    /// <summary>
    /// FR-EMP-01/02/03 | FR-EMP-10: Create employee + suggested work email.
    /// Min Role: HR Executive
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Manager,SystemAdmin")]
    public async Task<IActionResult> CreateEmployee([FromBody] CreateEmployeeCommand command)
    {
        var result = await _mediator.Send(command);
        if (!result.Success) return Conflict(result);
        return CreatedAtAction(nameof(GetEmployee), new { id = result.Data!.Id }, result);
    }

    // ── GET /api/employees ───────────────────────────────────────────────────
    /// <summary>
    /// Paginated and filterable employee list. Min Role: HR Executive
    /// </summary>
    [HttpGet]
    [Authorize(Roles = "Manager,PayrollAdmin,SystemAdmin")]
    public async Task<IActionResult> GetEmployees(
        [FromQuery] string? department,
        [FromQuery] string? branch,
        [FromQuery] string? status,
        [FromQuery] string? employmentType,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var result = await _mediator.Send(
            new GetAllEmployeesQuery(department, branch, status, employmentType, search, page, pageSize));
        return Ok(result);
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetMyEmployeeProfile()
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");
        var email = User.FindFirstValue(ClaimTypes.Email)
            ?? User.FindFirstValue("email");

        if (string.IsNullOrWhiteSpace(userIdText) && string.IsNullOrWhiteSpace(email))
            return Unauthorized();

        Guid.TryParse(userIdText, out var userId);

        var employeeId = await _employeeDb.Employees
            .AsNoTracking()
            .Where(e =>
                (userId != Guid.Empty && e.UserId == userId) ||
                (!string.IsNullOrWhiteSpace(email) && e.Email == email))
            .Select(e => e.Id)
            .FirstOrDefaultAsync();

        if (employeeId != Guid.Empty)
        {
            var result = await _mediator.Send(new GetEmployeeByIdQuery(employeeId));
            if (result.Success) return Ok(result);
        }

        var firstName = User.FindFirstValue("firstName") ?? "System";
        var lastName = User.FindFirstValue("lastName") ?? "Administrator";
        var role = User.FindAll(ClaimTypes.Role).Select(c => c.Value).FirstOrDefault()
            ?? User.FindAll("role").Select(c => c.Value).FirstOrDefault()
            ?? "SystemAdmin";

        var synthetic = new EmployeeListDto
        {
            Id = userId == Guid.Empty ? Guid.Empty : userId,
            EmployeeCode = string.Empty,
            FullName = $"{firstName} {lastName}".Trim(),
            Email = email ?? string.Empty,
            Phone = string.Empty,
            Department = "Administration",
            Designation = role,
            Branch = string.Empty,
            EmploymentType = string.Empty,
            Status = "Active",
            JoiningDate = DateTime.UtcNow.Date
        };

        return Ok(Result<EmployeeListDto>.ReturnSuccess(synthetic));
    }

    public record UpdateMyEmployeeProfileRequest(
        string? Phone,
        string? PersonalEmail,
        string? Address,
        string? City,
        string? State,
        string? PinCode,
        string? ProfilePictureUrl,
        List<EmergencyContactDto>? EmergencyContacts);

    [HttpPut("me")]
    public async Task<IActionResult> UpdateMyEmployeeProfile([FromBody] UpdateMyEmployeeProfileRequest request)
    {
        var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");
        var email = User.FindFirstValue(ClaimTypes.Email)
            ?? User.FindFirstValue("email");

        Guid.TryParse(userIdText, out var userId);
        var employee = await _employeeDb.Employees
            .Include(e => e.EmergencyContacts)
            .FirstOrDefaultAsync(e =>
                (userId != Guid.Empty && e.UserId == userId) ||
                (!string.IsNullOrWhiteSpace(email) && e.Email == email));

        if (employee is null)
            return NotFound(Result<EmployeeDto>.ReturnFailure("Employee profile not found for the current user."));

        employee.Phone = request.Phone ?? employee.Phone;
        employee.PersonalEmail = request.PersonalEmail;
        employee.Address = request.Address;
        employee.City = request.City;
        employee.State = request.State;
        employee.PinCode = request.PinCode;
        employee.ProfilePictureUrl = request.ProfilePictureUrl;

        if (request.EmergencyContacts is not null)
        {
            _employeeDb.EmergencyContacts.RemoveRange(employee.EmergencyContacts);
            foreach (var contact in request.EmergencyContacts)
            {
                _employeeDb.EmergencyContacts.Add(new Employee.Domain.Entities.EmergencyContact
                {
                    EmployeeId = employee.Id,
                    FullName = contact.FullName,
                    Relationship = contact.Relationship,
                    Phone = contact.Phone,
                    Email = contact.Email,
                    IsPrimary = contact.IsPrimary
                });
            }
        }

        await _employeeDb.SaveChangesAsync();

        var result = await _mediator.Send(new GetEmployeeByIdQuery(employee.Id));
        return Ok(result);
    }

    // ── GET /api/employees/org-chart ─────────────────────────────────────────
    /// <summary>
    /// FR-EMP-06: Organization chart based on reporting hierarchy. Min Role: HR Executive
    /// </summary>
    [HttpGet("org-chart")]
    [Authorize(Roles = "Manager,SystemAdmin")]
    public async Task<IActionResult> GetOrgChart()
    {
        var result = await _mediator.Send(new GetOrgChartQuery());
        return Ok(result);
    }

    // ── POST /api/employees/bulk-import ──────────────────────────────────────
    /// <summary>
    /// FR-EMP-08: Bulk import employees from pre-parsed CSV/Excel rows with row-level error reporting.
    /// Min Role: HR Manager
    /// </summary>
    [HttpPost("bulk-import")]
    [Authorize(Roles = "Manager,SystemAdmin")]
    public async Task<IActionResult> BulkImport([FromBody] List<BulkImportRow> rows)
    {
        var result = await _mediator.Send(new BulkImportEmployeesCommand(rows));
        return Ok(result);
    }

    // ── GET /api/employees/{id} ──────────────────────────────────────────────
    /// <summary>
    /// Full employee profile with emergency contacts and employment history.
    /// Min Role: HR Executive
    /// </summary>
    [HttpGet("{id:guid}")]
    [Authorize(Roles = "Manager,PayrollAdmin,SystemAdmin")]
    public async Task<IActionResult> GetEmployee(Guid id)
    {
        try
        {
            var result = await _mediator.Send(new GetEmployeeByIdQuery(id));
            if (!result.Success) return NotFound(result);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load employee profile {EmployeeId}", id);
            return NotFound(Result<EmployeeDto>.ReturnFailure("Employee not found."));
        }
    }

    // ── PUT /api/employees/{id} ───────────────────────────────────────────────
    /// <summary>
    /// FR-EMP-03 / FR-EMP-09: Full update; records employment history on dept/designation change.
    /// Min Role: HR Executive
    /// </summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Manager,SystemAdmin")]
    public async Task<IActionResult> UpdateEmployee(Guid id, [FromBody] UpdateEmployeeCommand command)
    {
        if (id != command.Id)
            return BadRequest("Route ID and body ID must match.");
        var result = await _mediator.Send(command);
        if (!result.Success) return NotFound(result);
        return Ok(result);
    }

    // ── PATCH /api/employees/{id}/status ─────────────────────────────────────
    /// <summary>
    /// FR-EMP-07: Status lifecycle — Active | Probation | NoticePeriod | Suspended | Resigned | Terminated | Alumni.
    /// Min Role: HR Manager
    /// </summary>
    [HttpPatch("{id:guid}/status")]
    [Authorize(Roles = "Manager,SystemAdmin")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateEmployeeStatusCommand command)
    {
        if (id != command.Id)
            return BadRequest("Route ID and body ID must match.");
        var result = await _mediator.Send(command);
        if (!result.Success) return BadRequest(result);
        return Ok(result);
    }

    // ── GET /api/employees/{id}/documents ────────────────────────────────────
    /// <summary>
    /// FR-EMP-05: List all uploaded documents for an employee with version history.
    /// Min Role: HR Executive
    /// </summary>
    [HttpGet("{id:guid}/documents")]
    [Authorize(Roles = "Manager,SystemAdmin")]
    public async Task<IActionResult> GetDocuments(Guid id)
    {
        var result = await _mediator.Send(new GetEmployeeDocumentsQuery(id));
        if (!result.Success) return NotFound(result);
        return Ok(result);
    }

    // ── POST /api/employees/{id}/documents ───────────────────────────────────
    /// <summary>
    /// FR-EMP-05: Upload a document for an employee. Auto-versions per document type.
    /// BlobUrl should be the Azure Blob URL obtained after client-side upload.
    /// Min Role: HR Executive
    /// </summary>
    [HttpPost("{id:guid}/documents")]
    [Authorize(Roles = "Manager,SystemAdmin")]
    public async Task<IActionResult> UploadDocument(Guid id, [FromBody] UploadDocumentCommand command)
    {
        if (id != command.EmployeeId)
            return BadRequest("Route ID and body EmployeeId must match.");
        var result = await _mediator.Send(command);
        if (!result.Success) return NotFound(result);
        return Ok(result);
    }

    // ════════════════════════════════════════════════════════════════════════
    // Emergency Contacts — FR-EMP-02
    // ════════════════════════════════════════════════════════════════════════

    /// <summary>Add an emergency contact for an employee. Min Role: HR Executive</summary>
    [HttpPost("{id:guid}/emergency-contacts")]
    [Authorize(Roles = "Manager,SystemAdmin")]
    public async Task<IActionResult> AddEmergencyContact(Guid id, [FromBody] AddEmergencyContactCommand command)
    {
        if (id != command.EmployeeId)
            return BadRequest("Route ID and body EmployeeId must match.");
        var result = await _mediator.Send(command);
        if (!result.Success) return NotFound(result);
        return Ok(result);
    }

    /// <summary>Remove an emergency contact. Min Role: HR Executive</summary>
    [HttpDelete("emergency-contacts/{contactId:guid}")]
    [Authorize(Roles = "Manager,SystemAdmin")]
    public async Task<IActionResult> RemoveEmergencyContact(Guid contactId)
    {
        var result = await _mediator.Send(new RemoveEmergencyContactCommand(contactId));
        if (!result.Success) return NotFound(result);
        return Ok(result);
    }

    // ════════════════════════════════════════════════════════════════════════
    // Soft Delete — System Admin only
    // ════════════════════════════════════════════════════════════════════════

    /// <summary>Soft delete an employee (sets IsDeleted = true, Status = Inactive). Min Role: System Admin</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "SystemAdmin")]
    public async Task<IActionResult> DeleteEmployee(Guid id)
    {
        var result = await _mediator.Send(new DeleteEmployeeCommand(id));
        if (!result.Success) return NotFound(result);
        return Ok(result);
    }
}
