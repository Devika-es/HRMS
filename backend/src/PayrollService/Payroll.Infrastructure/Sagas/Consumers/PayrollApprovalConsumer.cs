using HRMS.Messaging.Events;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Payroll.Application.Interfaces;
using Payroll.Domain.Entities;

namespace Payroll.Infrastructure.Sagas.Consumers;

/// <summary>
/// Handles HR and Finance approval/rejection commands.
/// Updates PayrollRun.Status in the database and re-publishes the event
/// so the saga state machine can transition states.
/// </summary>
public class PayrollHRApprovalConsumer : IConsumer<ApprovePayrollByHRCommand>
{
    private readonly IPayrollDbContext _context;

    public PayrollHRApprovalConsumer(IPayrollDbContext context) => _context = context;

    public async Task Consume(ConsumeContext<ApprovePayrollByHRCommand> context)
    {
        var run = await _context.PayrollRuns
            .FirstOrDefaultAsync(r => r.Id == context.Message.PayrollRunId, context.CancellationToken)
            ?? throw new InvalidOperationException($"PayrollRun {context.Message.PayrollRunId} not found.");

        run.Status = PayrollStatus.ApprovedByHR;
        run.ApprovedByHR = context.Message.ApprovedBy;
        await _context.SaveChangesAsync(context.CancellationToken);
    }
}

public class PayrollHRRejectionConsumer : IConsumer<RejectPayrollByHRCommand>
{
    private readonly IPayrollDbContext _context;

    public PayrollHRRejectionConsumer(IPayrollDbContext context) => _context = context;

    public async Task Consume(ConsumeContext<RejectPayrollByHRCommand> context)
    {
        var run = await _context.PayrollRuns
            .FirstOrDefaultAsync(r => r.Id == context.Message.PayrollRunId, context.CancellationToken)
            ?? throw new InvalidOperationException($"PayrollRun {context.Message.PayrollRunId} not found.");

        // Compensating transaction: revert to Draft so it can be re-submitted
        run.Status = PayrollStatus.Draft;
        run.ApprovedByHR = null;
        await _context.SaveChangesAsync(context.CancellationToken);
    }
}

public class PayrollFinanceApprovalConsumer : IConsumer<ApprovePayrollByFinanceCommand>
{
    private readonly IPayrollDbContext _context;

    public PayrollFinanceApprovalConsumer(IPayrollDbContext context) => _context = context;

    public async Task Consume(ConsumeContext<ApprovePayrollByFinanceCommand> context)
    {
        var run = await _context.PayrollRuns
            .FirstOrDefaultAsync(r => r.Id == context.Message.PayrollRunId, context.CancellationToken)
            ?? throw new InvalidOperationException($"PayrollRun {context.Message.PayrollRunId} not found.");

        run.Status = PayrollStatus.ApprovedByFinance;
        run.ApprovedByFinance = context.Message.ApprovedBy;
        await _context.SaveChangesAsync(context.CancellationToken);
    }
}

public class PayrollFinanceRejectionConsumer : IConsumer<RejectPayrollByFinanceCommand>
{
    private readonly IPayrollDbContext _context;

    public PayrollFinanceRejectionConsumer(IPayrollDbContext context) => _context = context;

    public async Task Consume(ConsumeContext<RejectPayrollByFinanceCommand> context)
    {
        var run = await _context.PayrollRuns
            .FirstOrDefaultAsync(r => r.Id == context.Message.PayrollRunId, context.CancellationToken)
            ?? throw new InvalidOperationException($"PayrollRun {context.Message.PayrollRunId} not found.");

        // Compensating transaction: revert to UnderReview for HR to re-evaluate
        run.Status = PayrollStatus.UnderReview;
        run.ApprovedByFinance = null;
        await _context.SaveChangesAsync(context.CancellationToken);
    }
}
