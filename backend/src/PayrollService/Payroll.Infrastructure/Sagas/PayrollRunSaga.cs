using HRMS.Messaging.Events;
using MassTransit;
using Payroll.Domain.Entities;

namespace Payroll.Infrastructure.Sagas;

public class PayrollRunSaga : MassTransitStateMachine<PayrollSagaState>
{
    public State Computing { get; private set; } = null!;
    public State UnderReview { get; private set; } = null!;
    public State ApprovedByHR { get; private set; } = null!;
    public State GeneratingPayslips { get; private set; } = null!;
    public State Disbursed { get; private set; } = null!;
    public State Cancelled { get; private set; } = null!;

    public Event<InitiatePayrollRunCommand> PayrollInitiated { get; private set; } = null!;
    public Event<PayrollComputationCompletedEvent> ComputationCompleted { get; private set; } = null!;
    public Event<PayrollComputationFailedEvent> ComputationFailed { get; private set; } = null!;
    public Event<ApprovePayrollByHRCommand> HRApproved { get; private set; } = null!;
    public Event<RejectPayrollByHRCommand> HRRejected { get; private set; } = null!;
    public Event<ApprovePayrollByFinanceCommand> FinanceApproved { get; private set; } = null!;
    public Event<RejectPayrollByFinanceCommand> FinanceRejected { get; private set; } = null!;
    public Event<PayslipsGeneratedEvent> PayslipsGenerated { get; private set; } = null!;
    public Event<PayrollDisbursedEvent> PayrollDisbursed { get; private set; } = null!;

    public PayrollRunSaga()
    {
        InstanceState(x => x.CurrentState);

        Event(() => PayrollInitiated, x => x.CorrelateById(ctx => ctx.Message.CorrelationId));
        Event(() => ComputationCompleted, x => x.CorrelateById(ctx => ctx.Message.CorrelationId));
        Event(() => ComputationFailed, x => x.CorrelateById(ctx => ctx.Message.CorrelationId));
        Event(() => HRApproved, x => x.CorrelateById(ctx => ctx.Message.CorrelationId));
        Event(() => HRRejected, x => x.CorrelateById(ctx => ctx.Message.CorrelationId));
        Event(() => FinanceApproved, x => x.CorrelateById(ctx => ctx.Message.CorrelationId));
        Event(() => FinanceRejected, x => x.CorrelateById(ctx => ctx.Message.CorrelationId));
        Event(() => PayslipsGenerated, x => x.CorrelateById(ctx => ctx.Message.CorrelationId));
        Event(() => PayrollDisbursed, x => x.CorrelateById(ctx => ctx.Message.CorrelationId));

        Initially(
            When(PayrollInitiated)
                .Then(ctx =>
                {
                    ctx.Saga.Period = ctx.Message.Period;
                    ctx.Saga.PayGroup = ctx.Message.PayGroup;
                    ctx.Saga.InitiatedBy = ctx.Message.InitiatedBy;
                    ctx.Saga.UpdatedAt = DateTime.UtcNow;
                })
                .PublishAsync(ctx => ctx.Init<StartPayrollComputationCommand>(new
                {
                    CorrelationId = ctx.Saga.CorrelationId,
                    PayrollRunId = ctx.Saga.PayrollRunId,
                    Period = ctx.Saga.Period,
                    PayGroup = ctx.Saga.PayGroup
                }))
                .TransitionTo(Computing)
        );

        During(Computing,
            When(ComputationCompleted)
                .Then(ctx =>
                {
                    ctx.Saga.PayrollRunId = ctx.Message.PayrollRunId;
                    ctx.Saga.TotalGross = ctx.Message.TotalGross;
                    ctx.Saga.TotalNet = ctx.Message.TotalNet;
                    ctx.Saga.EmployeeCount = ctx.Message.EmployeeCount;
                    ctx.Saga.UpdatedAt = DateTime.UtcNow;
                })
                .TransitionTo(UnderReview),

            When(ComputationFailed)
                .Then(ctx =>
                {
                    ctx.Saga.FailureReason = ctx.Message.Reason;
                    ctx.Saga.UpdatedAt = DateTime.UtcNow;
                })
                .PublishAsync(ctx => ctx.Init<PayrollRunCancelledEvent>(new
                {
                    CorrelationId = ctx.Saga.CorrelationId,
                    PayrollRunId = ctx.Saga.PayrollRunId,
                    Reason = ctx.Message.Reason
                }))
                .TransitionTo(Cancelled)
        );

        During(UnderReview,
            When(HRApproved)
                .Then(ctx =>
                {
                    ctx.Saga.HRApprovedBy = ctx.Message.ApprovedBy;
                    ctx.Saga.UpdatedAt = DateTime.UtcNow;
                })
                .TransitionTo(ApprovedByHR),

            When(HRRejected)
                .Then(ctx =>
                {
                    ctx.Saga.FailureReason = ctx.Message.Reason;
                    ctx.Saga.UpdatedAt = DateTime.UtcNow;
                })
                .PublishAsync(ctx => ctx.Init<PayrollRunCancelledEvent>(new
                {
                    CorrelationId = ctx.Saga.CorrelationId,
                    PayrollRunId = ctx.Saga.PayrollRunId,
                    Reason = $"Rejected by HR: {ctx.Message.Reason}"
                }))
                .TransitionTo(Cancelled)
        );

        During(ApprovedByHR,
            When(FinanceApproved)
                .Then(ctx =>
                {
                    ctx.Saga.FinanceApprovedBy = ctx.Message.ApprovedBy;
                    ctx.Saga.UpdatedAt = DateTime.UtcNow;
                })
                .PublishAsync(ctx => ctx.Init<GeneratePayslipsCommand>(new
                {
                    CorrelationId = ctx.Saga.CorrelationId,
                    PayrollRunId = ctx.Saga.PayrollRunId
                }))
                .TransitionTo(GeneratingPayslips),

            When(FinanceRejected)
                .Then(ctx =>
                {
                    ctx.Saga.FailureReason = ctx.Message.Reason;
                    ctx.Saga.UpdatedAt = DateTime.UtcNow;
                })
                .PublishAsync(ctx => ctx.Init<PayrollRunCancelledEvent>(new
                {
                    CorrelationId = ctx.Saga.CorrelationId,
                    PayrollRunId = ctx.Saga.PayrollRunId,
                    Reason = $"Rejected by Finance: {ctx.Message.Reason}"
                }))
                .TransitionTo(Cancelled)
        );

        During(GeneratingPayslips,
            When(PayslipsGenerated)
                .Then(ctx => ctx.Saga.UpdatedAt = DateTime.UtcNow)
                .PublishAsync(ctx => ctx.Init<DisbursePayrollCommand>(new
                {
                    CorrelationId = ctx.Saga.CorrelationId,
                    PayrollRunId = ctx.Saga.PayrollRunId
                }))
                .TransitionTo(Disbursed)
        );

        During(Disbursed,
            When(PayrollDisbursed)
                .Then(ctx => ctx.Saga.UpdatedAt = DateTime.UtcNow)
                .Finalize()
        );

        SetCompletedWhenFinalized();
    }
}
