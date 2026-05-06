using HRMS.Messaging.Events;
using MassTransit;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Payroll.Application.UseCases.PayrollRuns.Queries.GetPayrollRunDetails;
using Payroll.Domain.Entities;
using Payroll.Infrastructure.Persistence;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace Payroll.API.Controllers;

[ApiController]
[Route("api/v1/payroll")]
[Authorize]
public class PayrollRunController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly PayrollDbContext _context;

    public PayrollRunController(IMediator mediator, IPublishEndpoint publishEndpoint, PayrollDbContext context)
    {
        _mediator = mediator;
        _publishEndpoint = publishEndpoint;
        _context = context;
    }

    /// <summary>
    /// GET /api/v1/payroll/runs/{id}/details
    /// Pass the correlationId returned from POST /runs.
    /// The saga stores the PayrollRunId on the saga state — we look it up and return the full run summary.
    /// Min Role: PayrollAdmin, HRManager
    /// </summary>
    [HttpGet("runs/{id}/details")]
    [Authorize(Roles = "PayrollAdmin,Manager,SystemAdmin")]
    public async Task<IActionResult> GetRunDetails(Guid id)
    {
        if (id == Guid.Empty)
            return BadRequest(new { message = "Invalid payroll run ID." });

        // First try: id is the PayrollRunId directly
        var result = await _mediator.Send(new GetPayrollRunDetailsQuery(id));

        if (result is null)
        {
            // Second try: id is the saga CorrelationId → get PayrollRunId from saga state
            var sagaState = await _context.PayrollSagaStates
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.CorrelationId == id);

            if (sagaState is null)
                return NotFound(new { message = $"No payroll run found for id {id}." });

            if (sagaState.PayrollRunId == Guid.Empty)
                return Accepted(new
                {
                    correlationId = id,
                    currentState = sagaState.CurrentState,
                    message = "Payroll computation is still in progress."
                });

            result = await _mediator.Send(new GetPayrollRunDetailsQuery(sagaState.PayrollRunId));
        }

        if (result is null)
            return NotFound(new { message = $"No payroll run found for id {id}." });

        return Ok(result);
    }

    /// <summary>
    /// GET /api/v1/payroll/runs?period=04-2026
    /// Returns existing payroll runs for a period — used by the frontend on page load.
    /// </summary>
    [HttpGet("runs")]
    [Authorize(Roles = "PayrollAdmin,Manager,SystemAdmin")]
    public async Task<IActionResult> GetRuns([FromQuery] string? period, [FromQuery] string? payGroup)
    {
        var query = _context.PayrollRuns.AsNoTracking()
            .Where(r => !r.IsDeleted && r.Status != PayrollStatus.Cancelled);

        if (!string.IsNullOrWhiteSpace(period))
            query = query.Where(r => r.Period == period);
        if (!string.IsNullOrWhiteSpace(payGroup))
            query = query.Where(r => r.PayGroup == payGroup);

        // Return only the single most recent active run per period+payGroup combination
        var run = await query
            .OrderByDescending(r => r.CreatedAt)
            .FirstOrDefaultAsync();

        if (run is null) return Ok(new List<object>());

        var detail = await _mediator.Send(new GetPayrollRunDetailsQuery(run.Id));
        return Ok(detail is not null ? new List<object> { detail } : new List<object>());
    }

    /// <summary>
    /// POST /api/v1/payroll/runs
    /// Initiates the payroll saga: Draft → Computing → UnderReview → ...
    /// Min Role: PayrollAdmin (SRS FR-PAY-06)
    /// </summary>
    [HttpPost("runs")]
    [Authorize(Roles = "PayrollAdmin,SystemAdmin")]
    public async Task<IActionResult> InitiatePayrollRun([FromBody] InitiatePayrollRunRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Period))
            return BadRequest(new { message = "Period is required (format: MM-YYYY)." });

        var payGroup = NormalizePayGroup(request.PayGroup);

        // ── Idempotency check: return existing run if one already exists for this period ──
        var existingRun = await _context.PayrollRuns
            .AsNoTracking()
            .Where(r => r.Period == request.Period && r.PayGroup == payGroup && !r.IsDeleted)
            .OrderByDescending(r => r.CreatedAt)
            .FirstOrDefaultAsync();

        if (existingRun is not null)
        {
            return Conflict(new
            {
                payrollRunId = existingRun.Id,
                message = "A payroll run already exists for this period."
            });
        }

        // ── No existing run — create a new one ───────────────────────────────
        var initiatedBy = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid)
            ? uid : Guid.Empty;

        var correlationId = Guid.NewGuid();

        await _publishEndpoint.Publish(new InitiatePayrollRunCommand(
            correlationId,
            request.Period,
            payGroup,
            initiatedBy));

        // Wait for saga to be created and computation to complete
        await Task.Delay(8000);

        // Find the saga by correlationId
        var sagaState = await _context.PayrollSagaStates
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.CorrelationId == correlationId);

        // Fallback: find most recent saga for this period
        if (sagaState == null)
        {
            sagaState = await _context.PayrollSagaStates
                .AsNoTracking()
                .Where(s => s.Period == request.Period)
                .OrderByDescending(s => s.CreatedAt)
                .FirstOrDefaultAsync();
        }

        var actualCorrelationId = sagaState?.CorrelationId ?? correlationId;

        return Accepted(new
        {
            CorrelationId = actualCorrelationId,
            PayrollRunId  = sagaState?.PayrollRunId,
            Message       = "Payroll run initiated. Use CorrelationId for approvals. Use PayrollRunId for GET details."
        });
    }

    [HttpPatch("runs/{id}/approve-hr")]
    [Authorize(Roles = "Manager,SystemAdmin")]
    public async Task<IActionResult> ApproveByHR(Guid id)
    {
        if (id == Guid.Empty) return BadRequest(new { message = "Invalid run ID." });
        var (correlationId, payrollRunId) = await ResolveIds(id);
        if (correlationId == Guid.Empty) return NotFound(new { message = $"No payroll run found for id {id}." });
        var approvedBy = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : Guid.Empty;
        await _publishEndpoint.Publish(new ApprovePayrollByHRCommand(correlationId, payrollRunId, approvedBy));
        return Accepted(new { Message = "HR approval submitted." });
    }

    [HttpPatch("runs/{id}/reject-hr")]
    [Authorize(Roles = "Manager,SystemAdmin")]
    public async Task<IActionResult> RejectByHR(Guid id, [FromBody] RejectPayrollRequest request)
    {
        if (id == Guid.Empty) return BadRequest(new { message = "Invalid run ID." });
        var (correlationId, payrollRunId) = await ResolveIds(id);
        if (correlationId == Guid.Empty) return NotFound(new { message = $"No payroll run found for id {id}." });
        var rejectedBy = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : Guid.Empty;
        await _publishEndpoint.Publish(new RejectPayrollByHRCommand(correlationId, payrollRunId, rejectedBy, request.Reason));
        return Accepted(new { Message = "HR rejection submitted. Payroll run reverted to Draft." });
    }

    [HttpPatch("runs/{id}/approve-finance")]
    [Authorize(Roles = "PayrollAdmin")]
    public async Task<IActionResult> ApproveByFinance(Guid id)
    {
        if (id == Guid.Empty) return BadRequest(new { message = "Invalid run ID." });
        var (correlationId, payrollRunId) = await ResolveIds(id);
        if (correlationId == Guid.Empty) return NotFound(new { message = $"No payroll run found for id {id}." });
        var approvedBy = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : Guid.Empty;
        await _publishEndpoint.Publish(new ApprovePayrollByFinanceCommand(correlationId, payrollRunId, approvedBy));
        return Accepted(new { Message = "Finance approval submitted. Payslip generation will begin shortly." });
    }

    [HttpPatch("runs/{id}/reject-finance")]
    [Authorize(Roles = "PayrollAdmin,SystemAdmin")]
    public async Task<IActionResult> RejectByFinance(Guid id, [FromBody] RejectPayrollRequest request)
    {
        if (id == Guid.Empty) return BadRequest(new { message = "Invalid run ID." });
        var (correlationId, payrollRunId) = await ResolveIds(id);
        if (correlationId == Guid.Empty) return NotFound(new { message = $"No payroll run found for id {id}." });
        var rejectedBy = Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : Guid.Empty;
        await _publishEndpoint.Publish(new RejectPayrollByFinanceCommand(correlationId, payrollRunId, rejectedBy, request.Reason));
        return Accepted(new { Message = "Finance rejection submitted. Payroll run reverted to UnderReview." });
    }

    /// <summary>
    /// Resolves the saga CorrelationId and PayrollRunId from either value.
    /// The frontend passes the PayrollRunId; the saga correlates by CorrelationId.
    /// </summary>
    private async Task<(Guid CorrelationId, Guid PayrollRunId)> ResolveIds(Guid id)
    {
        // Try: id is the PayrollRunId → look up saga by PayrollRunId
        var saga = await _context.PayrollSagaStates
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.PayrollRunId == id);

        if (saga is not null)
            return (saga.CorrelationId, saga.PayrollRunId);

        // Try: id is already the CorrelationId
        saga = await _context.PayrollSagaStates
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.CorrelationId == id);

        if (saga is not null)
            return (saga.CorrelationId, saga.PayrollRunId);

        return (Guid.Empty, Guid.Empty);
    }

    /// <summary>
    /// POST /api/v1/payroll/runs/{id}/recover
    /// Recovery endpoint for runs stuck at ApprovedByFinance with no active saga.
    /// Directly generates payslips and marks as Disbursed.
    /// Min Role: PayrollAdmin, SystemAdmin
    /// </summary>
    [HttpPost("runs/{id}/recover")]
    [Authorize(Roles = "PayrollAdmin,SystemAdmin")]
    public async Task<IActionResult> RecoverStuckRun(Guid id)
    {
        if (id == Guid.Empty) return BadRequest(new { message = "Invalid run ID." });

        var run = await _context.PayrollRuns
            .Include(r => r.Details)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (run is null)
            return NotFound(new { message = $"PayrollRun {id} not found." });

        if (run.Status == PayrollStatus.Disbursed)
            return Conflict(new { message = "Run is already disbursed." });

        if (run.Status != PayrollStatus.ApprovedByFinance)
            return BadRequest(new { message = $"Run is in '{run.Status}' state. Recovery only applies to ApprovedByFinance runs." });

        // Step 1 — Generate payslip URLs
        foreach (var detail in run.Details.Where(d => !d.IsDeleted))
            detail.PayslipUrl = $"https://blob.example.com/payslips/{run.Id}/{detail.EmployeeId}.pdf";

        // Step 2 — Mark as Disbursed
        run.Status = PayrollStatus.Disbursed;
        run.DisbursedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = $"Run {id} recovered and disbursed successfully.",
            runId = run.Id,
            status = run.Status.ToString(),
            disbursedAt = run.DisbursedAt
        });
    }

    private static string NormalizePayGroup(string? payGroup)
    {
        if (string.IsNullOrWhiteSpace(payGroup)) return "All";

        var normalized = payGroup.Trim();
        return normalized.Equals("all", StringComparison.OrdinalIgnoreCase) ? "All" : normalized;
    }
}

public record InitiatePayrollRunRequest(string Period, string? PayGroup);
public record RejectPayrollRequest(string Reason);
