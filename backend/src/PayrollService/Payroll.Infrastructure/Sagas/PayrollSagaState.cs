using MassTransit;

namespace Payroll.Infrastructure.Sagas;

/// <summary>
/// Persisted state for the PayrollRun Saga.
/// Tracks the current step of the UC-03 payroll workflow:
/// Initial → Computing → UnderReview → ApprovedByHR → ApprovedByFinance
///         → GeneratingPayslips → Disbursed | Cancelled
/// </summary>
public class PayrollSagaState : SagaStateMachineInstance
{
    public Guid CorrelationId { get; set; }
    public string CurrentState { get; set; } = string.Empty;

    public Guid PayrollRunId { get; set; }
    public string Period { get; set; } = string.Empty;
    public string PayGroup { get; set; } = string.Empty;
    public Guid InitiatedBy { get; set; }

    // Populated after computation
    public decimal TotalGross { get; set; }
    public decimal TotalNet { get; set; }
    public int EmployeeCount { get; set; }

    // Approval actors
    public Guid? HRApprovedBy { get; set; }
    public Guid? FinanceApprovedBy { get; set; }

    // Failure tracking
    public string? FailureReason { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Required for MassTransit EF optimistic concurrency
    public byte[]? RowVersion { get; set; }
}
