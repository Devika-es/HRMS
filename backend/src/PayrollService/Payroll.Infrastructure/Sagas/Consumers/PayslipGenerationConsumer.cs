using HRMS.Messaging.Events;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Payroll.Application.Interfaces;
using Payroll.Domain.Entities;

namespace Payroll.Infrastructure.Sagas.Consumers;

/// <summary>
/// Handles GeneratePayslipsCommand — generates payslip records for each employee
/// in the run (UC-03 Steps 12–14). In production this would call a PDF generation
/// service and upload to Azure Blob. Here we set a placeholder URL per employee.
/// On completion → publishes PayslipsGeneratedEvent
/// </summary>
public class PayslipGenerationConsumer : IConsumer<GeneratePayslipsCommand>
{
    private readonly IPayrollDbContext _context;

    public PayslipGenerationConsumer(IPayrollDbContext context) => _context = context;

    public async Task Consume(ConsumeContext<GeneratePayslipsCommand> context)
    {
        var msg = context.Message;

        var details = await _context.EmployeePayrollDetails
            .Where(d => d.RunId == msg.PayrollRunId && !d.IsDeleted)
            .ToListAsync(context.CancellationToken);

        foreach (var detail in details)
        {
            // Placeholder: in production, call QuestPDF / DinkToPdf and upload to Azure Blob
            detail.PayslipUrl = $"https://blob.example.com/payslips/{msg.PayrollRunId}/{detail.EmployeeId}.pdf";
        }

        await _context.SaveChangesAsync(context.CancellationToken);

        await context.Publish(new PayslipsGeneratedEvent(msg.CorrelationId, msg.PayrollRunId));
    }
}

/// <summary>
/// Handles DisbursePayrollCommand — locks the payroll run (status = Disbursed)
/// and publishes PayrollDisbursedEvent to finalize the saga (UC-03 Step 19).
/// Per SRS FR-PAY-13: once Disbursed, the run is immutable.
/// </summary>
public class DisbursementConsumer : IConsumer<DisbursePayrollCommand>
{
    private readonly IPayrollDbContext _context;

    public DisbursementConsumer(IPayrollDbContext context) => _context = context;

    public async Task Consume(ConsumeContext<DisbursePayrollCommand> context)
    {
        var msg = context.Message;

        var run = await _context.PayrollRuns
            .FirstOrDefaultAsync(r => r.Id == msg.PayrollRunId, context.CancellationToken)
            ?? throw new InvalidOperationException($"PayrollRun {msg.PayrollRunId} not found.");

        run.Status = PayrollStatus.Disbursed;
        run.DisbursedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(context.CancellationToken);

        await context.Publish(new PayrollDisbursedEvent(msg.CorrelationId, run.Id, run.DisbursedAt!.Value));
    }
}
