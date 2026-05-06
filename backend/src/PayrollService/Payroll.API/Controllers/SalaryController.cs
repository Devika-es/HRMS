using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Payroll.Application.Interfaces;
using Payroll.Application.UseCases.SalaryAssignments.Commands.AssignSalary;
using Payroll.Application.UseCases.SalaryComponents.Commands.CreateSalaryComponent;
using Payroll.Application.UseCases.SalaryComponents.Queries.GetComponents;
using Payroll.Application.UseCases.SalaryStructures.Commands.CreateSalaryStructure;
using Payroll.Application.UseCases.SalaryStructures.Queries.GetStructureById;
using Payroll.Infrastructure.Persistence;
using System.Security.Claims;
using System.Threading.Tasks;

namespace Payroll.API.Controllers;

[ApiController]
[Route("api/v1/payroll")]
[Authorize]
public class SalaryController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly PayrollDbContext _context;
    private readonly IEmployeeIdentityResolver _employeeIdentityResolver;

    public SalaryController(
        IMediator mediator,
        PayrollDbContext context,
        IEmployeeIdentityResolver employeeIdentityResolver)
    {
        _mediator = mediator;
        _context = context;
        _employeeIdentityResolver = employeeIdentityResolver;
    }

    [HttpGet("components")]
    [Authorize(Roles = "PayrollAdmin,Manager,SystemAdmin")]
    public async Task<IActionResult> GetComponents()
    {
        var result = await _mediator.Send(new GetComponentsQuery());
        return Ok(result);
    }

    [HttpPost("components")]
    public async Task<IActionResult> CreateComponent([FromBody] CreateSalaryComponentCommand command)
    {
        if (!CanWriteSalarySetup()) return Forbid();

        var result = await _mediator.Send(command);
        return Ok(result);
    }

    [HttpGet("structures/{id}")]
    public async Task<IActionResult> GetStructure(Guid id)
    {
        var result = await _mediator.Send(new GetStructureByIdQuery(id));
        if (result == null) return NotFound();
        return Ok(result);
    }

    [HttpGet("structures")]
    [Authorize(Roles = "PayrollAdmin,Manager,SystemAdmin")]
    public async Task<IActionResult> GetStructures()
    {
        var structures = await _context.SalaryStructures
            .Where(s => !s.IsDeleted && s.IsActive)
            .OrderBy(s => s.Name)
            .Select(s => new { id = s.Id, name = s.Name, description = s.Description, effectiveFrom = s.EffectiveFrom })
            .AsNoTracking()
            .ToListAsync();
        return Ok(structures);
    }

    [HttpPost("structures")]
    public async Task<IActionResult> CreateStructure([FromBody] CreateSalaryStructureCommand command)
    {
        if (!CanWriteSalarySetup()) return Forbid();

        var result = await _mediator.Send(command);
        return CreatedAtAction(nameof(GetStructure), new { id = result }, result);
    }

    [HttpPost("employees/{employeeRef}/assign")]
    public async Task<IActionResult> AssignSalary(string employeeRef, [FromBody] AssignSalaryRequest request)
    {
        if (!CanWriteSalarySetup()) return Forbid();

        if (request.StructureId == Guid.Empty)
            return BadRequest(new { message = "Structure ID is required." });

        if (request.CTC <= 0)
            return BadRequest(new { message = "Annual CTC must be greater than zero." });

        if (!await _context.SalaryStructures.AnyAsync(s => s.Id == request.StructureId && !s.IsDeleted))
            return BadRequest(new { message = $"Salary structure {request.StructureId} does not exist." });

        var employeeId = await ResolveEmployeeId(employeeRef);
        if (employeeId is null)
            return BadRequest(new { message = $"Employee '{employeeRef}' was not found in Payroll employee snapshots. Use a valid employee UUID or synced employee code." });

        if (!string.IsNullOrWhiteSpace(request.EmployeeId) &&
            Guid.TryParse(request.EmployeeId, out var bodyEmployeeId) &&
            bodyEmployeeId != employeeId.Value)
        {
            return BadRequest(new { message = "Employee ID in the request body does not match the URL." });
        }

        var command = new AssignSalaryCommand(
            employeeId.Value,
            request.StructureId,
            request.CTC,
            request.EffectiveFrom,
            request.RevisionReason);

        var result = await _mediator.Send(command);
        return Created($"/api/v1/payroll/employees/{employeeRef}/assignments/{result}", result);
    }

    [HttpGet("employees/{employeeRef}/salary-summary")]
    [Authorize(Roles = "SystemAdmin,PayrollAdmin,Manager,Employee")]
    public async Task<IActionResult> GetSalarySummary(string employeeRef)
    {
        var employeeId = await ResolveEmployeeId(employeeRef);
        if (employeeId is null)
            return NotFound(new { message = $"Employee '{employeeRef}' was not found in payroll records." });

        var assignment = await _context.EmployeeSalaryAssignments
            .Include(a => a.Structure)
            .Where(a => a.EmployeeId == employeeId.Value && !a.IsDeleted && a.EffectiveTo == null)
            .OrderByDescending(a => a.EffectiveFrom)
            .Select(a => new
            {
                employeeId = a.EmployeeId,
                currentCtc = a.CTC,
                salaryStructureId = a.StructureId,
                salaryStructureName = a.Structure != null ? a.Structure.Name : string.Empty,
                effectiveFrom = a.EffectiveFrom
            })
            .AsNoTracking()
            .FirstOrDefaultAsync();

        if (assignment is null)
            return NotFound(new { message = $"No active salary assignment found for employee {employeeId}." });

        return Ok(assignment);
    }

    private bool CanWriteSalarySetup()
    {
        var roles = User.FindAll(ClaimTypes.Role)
            .Concat(User.FindAll("role"))
            .Concat(User.FindAll("roles"))
            .Select(c => c.Value)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return roles.Overlaps(new[]
        {
            "PayrollAdmin",
            "Manager",
            "SystemAdmin"
        });
    }

    private async Task<Guid?> ResolveEmployeeId(string employeeRef)
    {
        if (Guid.TryParse(employeeRef, out var employeeId))
        {
            var snapshot = await _context.EmployeeSnapshots
                .FirstOrDefaultAsync(e => e.EmployeeId == employeeId);
            if (snapshot is not null)
                return snapshot.EmployeeId;

            var resolvedById = await _employeeIdentityResolver.ResolveAsync(
                new[] { employeeId },
                Array.Empty<string>());
            var identity = resolvedById.FirstOrDefault();
            if (identity is null)
                return null;

            await UpsertSnapshot(identity);
            return identity.EmployeeId;
        }

        var normalizedRef = employeeRef.Trim();
        var snapshotByCode = await _context.EmployeeSnapshots
            .FirstOrDefaultAsync(e => e.EmployeeCode == normalizedRef);
        if (snapshotByCode is not null)
            return snapshotByCode.EmployeeId;

        var resolvedByCode = await _employeeIdentityResolver.ResolveAsync(
            Array.Empty<Guid>(),
            new[] { normalizedRef });
        var codeIdentity = resolvedByCode.FirstOrDefault();
        if (codeIdentity is null)
            return null;

        await UpsertSnapshot(codeIdentity);
        return codeIdentity.EmployeeId;
    }

    private async Task UpsertSnapshot(EmployeeIdentity identity)
    {
        var snapshot = await _context.EmployeeSnapshots
            .FirstOrDefaultAsync(s => s.EmployeeId == identity.EmployeeId);

        if (snapshot is null)
        {
            _context.EmployeeSnapshots.Add(new Payroll.Domain.Entities.PayrollEmployeeSnapshot
            {
                EmployeeId = identity.EmployeeId,
                EmployeeCode = identity.EmployeeCode,
                FullName = identity.FullName
            });
        }
        else
        {
            snapshot.EmployeeCode = identity.EmployeeCode;
            snapshot.FullName = identity.FullName;
            snapshot.UpdatedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();
    }
}

public record AssignSalaryRequest(
    string? EmployeeId,
    Guid StructureId,
    decimal CTC,
    DateTime EffectiveFrom,
    string? RevisionReason
);
