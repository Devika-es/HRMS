using HRMS.Messaging.Events;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Payroll.Application.Interfaces;
using Payroll.Domain.Entities;

namespace Payroll.Infrastructure.Sagas.Consumers;

/// <summary>
/// Handles StartPayrollComputationCommand — performs the actual salary computation
/// for all employees in the pay group (UC-03 Steps 4–7).
/// On success  → publishes PayrollComputationCompletedEvent
/// On failure  → publishes PayrollComputationFailedEvent (triggers saga compensation)
/// </summary>
public class PayrollComputationConsumer : IConsumer<StartPayrollComputationCommand>
{
    private readonly IPayrollDbContext _context;
    private readonly ISalaryComputationService _computationService;

    public PayrollComputationConsumer(IPayrollDbContext context, ISalaryComputationService computationService)
    {
        _context = context;
        _computationService = computationService;
    }

    public async Task Consume(ConsumeContext<StartPayrollComputationCommand> context)
    {
        var msg = context.Message;
        var payGroup = NormalizePayGroup(msg.PayGroup);

        try
        {
            // Create or fetch the PayrollRun record
            var run = await _context.PayrollRuns
                .FirstOrDefaultAsync(r => r.Id == msg.PayrollRunId, context.CancellationToken);

            if (run is null)
            {
                var duplicateRun = await _context.PayrollRuns
                    .AsNoTracking()
                    .FirstOrDefaultAsync(
                        r => r.Period == msg.Period && r.PayGroup == payGroup,
                        context.CancellationToken);

                if (duplicateRun is not null)
                {
                    await context.Publish(new PayrollComputationFailedEvent(
                        msg.CorrelationId,
                        duplicateRun.Id,
                        "A payroll run already exists for this period."));
                    return;
                }

                run = new PayrollRun
                {
                    Id = msg.PayrollRunId == Guid.Empty ? Guid.NewGuid() : msg.PayrollRunId,
                    Period = msg.Period,
                    PayGroup = payGroup,
                    Status = PayrollStatus.Draft
                };
                _context.PayrollRuns.Add(run);
                await _context.SaveChangesAsync(context.CancellationToken);
            }

            // Fetch active salary assignments
            var assignments = await _context.EmployeeSalaryAssignments
                .Include(a => a.Structure)
                .Where(a => !a.IsDeleted && a.EffectiveTo == null)
                .ToListAsync(context.CancellationToken);

            if (!assignments.Any())
            {
                await context.Publish(new PayrollComputationFailedEvent(
                    msg.CorrelationId, run.Id, "No active salary assignments found for this pay group."));
                return;
            }

            // Reset run totals — we're recomputing from scratch (idempotent)
            run.TotalGross       = 0;
            run.TotalDeductions  = 0;
            run.TotalNet         = 0;
            run.EmployeeCount    = 0;

            const int workingDays = 22; // TODO: fetch from calendar service

            foreach (var assignment in assignments)
            {
                if (assignment.Structure is null) continue;

                // Fetch actual LOP days for this employee in this period
                var lopDays = await _context.LeaveLopRecords
                    .Where(r => r.EmployeeId == assignment.EmployeeId && r.Period == msg.Period)
                    .SumAsync(r => r.LopDays, context.CancellationToken);

                var gross    = _computationService.CalculateGross(assignment.CTC, assignment.Structure, lopDays, workingDays);
                var basic    = gross * 0.4m;
                var pfEmp    = _computationService.CalculatePF(basic);
                var pfEr     = pfEmp;
                var esiEmp   = _computationService.CalculateESI(gross);
                var esiEr    = Math.Round(gross * 0.0325m, 2);
                var tds      = _computationService.CalculateTDS(gross * 12);
                var totalDed = pfEmp + esiEmp + tds;

                // Resolve employee name/code from local snapshot
                var snapshot = await _context.EmployeeSnapshots
                    .FirstOrDefaultAsync(s => s.EmployeeId == assignment.EmployeeId, context.CancellationToken);

                // ── UPSERT: update existing row or insert new one ─────────────
                var existing = await _context.EmployeePayrollDetails
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(
                        d => d.RunId == run.Id && d.EmployeeId == assignment.EmployeeId,
                        context.CancellationToken);

                if (existing is not null)
                {
                    existing.EmployeeCode     = snapshot?.EmployeeCode;
                    existing.EmployeeFullName = snapshot?.FullName;
                    existing.GrossSalary      = gross;
                    existing.LOPDays          = lopDays;
                    existing.PFEmployee       = pfEmp;
                    existing.PFEmployer       = pfEr;
                    existing.ESIEmployee      = esiEmp;
                    existing.ESIEmployer      = esiEr;
                    existing.TDS              = tds;
                    existing.TotalDeductions  = totalDed;
                    existing.NetPay           = gross - totalDed;
                    existing.IsDeleted        = false;
                }
                else
                {
                    var detail = new EmployeePayrollDetail
                    {
                        RunId            = run.Id,
                        EmployeeId       = assignment.EmployeeId,
                        EmployeeCode     = snapshot?.EmployeeCode,
                        EmployeeFullName = snapshot?.FullName,
                        GrossSalary      = gross,
                        LOPDays          = lopDays,
                        PFEmployee       = pfEmp,
                        PFEmployer       = pfEr,
                        ESIEmployee      = esiEmp,
                        ESIEmployer      = esiEr,
                        TDS              = tds,
                        TotalDeductions  = totalDed,
                        NetPay           = gross - totalDed
                    };
                    _context.EmployeePayrollDetails.Add(detail);
                }

                run.TotalGross      += gross;
                run.TotalDeductions += totalDed;
                run.TotalNet        += gross - totalDed;
                run.EmployeeCount++;
            }

            // Advance status to UnderReview
            run.Status = PayrollStatus.UnderReview;
            await _context.SaveChangesAsync(context.CancellationToken);

            await context.Publish(new PayrollComputationCompletedEvent(
                msg.CorrelationId, run.Id, run.TotalGross, run.TotalNet, run.EmployeeCount));
        }
        catch (Exception ex)
        {
            await context.Publish(new PayrollComputationFailedEvent(
                msg.CorrelationId, msg.PayrollRunId, ex.Message));
        }
    }

    private static string NormalizePayGroup(string? payGroup)
    {
        if (string.IsNullOrWhiteSpace(payGroup)) return "All";

        var normalized = payGroup.Trim();
        return normalized.Equals("all", StringComparison.OrdinalIgnoreCase) ? "All" : normalized;
    }
}
