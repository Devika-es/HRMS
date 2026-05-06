using System;

namespace HRMS.Messaging.Events;

public record UserRegisteredEvent(Guid UserId, string Email, string FirstName, string LastName);

public record EmployeeCreatedEvent(Guid EmployeeId, string EmployeeCode, string FirstName, string LastName, string Email, string Department);

public record LeaveApprovedEvent(Guid LeaveRequestId, Guid EmployeeId, DateTime StartDate, DateTime EndDate, string LeaveType, bool IsUnpaid);

public record AttendanceMarkedEvent(Guid EmployeeId, DateTime Date, TimeSpan CheckIn, TimeSpan? CheckOut, bool IsLate);

public record PayrollProcessedEvent(Guid PayrollId, Guid EmployeeId, decimal GrossPay, decimal NetPay, string Month);

public record CandidateHiredEvent(
    Guid CandidateId,
    string FirstName,
    string LastName,
    string Email,
    string Department,
    string Designation = "Employee",
    decimal OfferedCtc = 0,
    DateTime? JoiningDate = null,
    string TargetRole = "Employee");

public record EmployeeStatusChangedEvent(Guid EmployeeId, string OldStatus, string NewStatus, DateTime? LastWorkingDate, string? Reason);

// ── Payroll Saga Events ───────────────────────────────────────────────────────

/// <summary>Triggers the saga — Payroll Admin initiates a new payroll run (UC-03 Step 3)</summary>
public record InitiatePayrollRunCommand(Guid CorrelationId, string Period, string PayGroup, Guid InitiatedBy) : MassTransit.CorrelatedBy<Guid>;

/// <summary>Saga → PayrollComputationConsumer: start background computation</summary>
public record StartPayrollComputationCommand(Guid CorrelationId, Guid PayrollRunId, string Period, string PayGroup) : MassTransit.CorrelatedBy<Guid>
{
    public StartPayrollComputationCommand() : this(Guid.Empty, Guid.Empty, string.Empty, string.Empty) { }
}

/// <summary>PayrollComputationConsumer → Saga: computation finished successfully</summary>
public record PayrollComputationCompletedEvent(Guid CorrelationId, Guid PayrollRunId, decimal TotalGross, decimal TotalNet, int EmployeeCount) : MassTransit.CorrelatedBy<Guid>
{
    public PayrollComputationCompletedEvent() : this(Guid.Empty, Guid.Empty, 0, 0, 0) { }
}

/// <summary>PayrollComputationConsumer → Saga: computation failed (triggers compensation)</summary>
public record PayrollComputationFailedEvent(Guid CorrelationId, Guid PayrollRunId, string Reason) : MassTransit.CorrelatedBy<Guid>
{
    public PayrollComputationFailedEvent() : this(Guid.Empty, Guid.Empty, string.Empty) { }
}

/// <summary>HR Manager approves the payroll run (UC-03 Step 10)</summary>
public record ApprovePayrollByHRCommand(Guid CorrelationId, Guid PayrollRunId, Guid ApprovedBy) : MassTransit.CorrelatedBy<Guid>
{
    public ApprovePayrollByHRCommand() : this(Guid.Empty, Guid.Empty, Guid.Empty) { }
}

/// <summary>HR Manager rejects the payroll run — triggers compensation</summary>
public record RejectPayrollByHRCommand(Guid CorrelationId, Guid PayrollRunId, Guid RejectedBy, string Reason) : MassTransit.CorrelatedBy<Guid>
{
    public RejectPayrollByHRCommand() : this(Guid.Empty, Guid.Empty, Guid.Empty, string.Empty) { }
}

/// <summary>Finance Manager approves the payroll run (UC-03 Step 11)</summary>
public record ApprovePayrollByFinanceCommand(Guid CorrelationId, Guid PayrollRunId, Guid ApprovedBy) : MassTransit.CorrelatedBy<Guid>
{
    public ApprovePayrollByFinanceCommand() : this(Guid.Empty, Guid.Empty, Guid.Empty) { }
}

/// <summary>Finance Manager rejects — triggers compensation</summary>
public record RejectPayrollByFinanceCommand(Guid CorrelationId, Guid PayrollRunId, Guid RejectedBy, string Reason) : MassTransit.CorrelatedBy<Guid>
{
    public RejectPayrollByFinanceCommand() : this(Guid.Empty, Guid.Empty, Guid.Empty, string.Empty) { }
}

/// <summary>Saga → PayslipGenerationConsumer: generate PDFs (UC-03 Step 12)</summary>
public record GeneratePayslipsCommand(Guid CorrelationId, Guid PayrollRunId) : MassTransit.CorrelatedBy<Guid>
{
    public GeneratePayslipsCommand() : this(Guid.Empty, Guid.Empty) { }
}

/// <summary>PayslipGenerationConsumer → Saga: all payslips generated</summary>
public record PayslipsGeneratedEvent(Guid CorrelationId, Guid PayrollRunId) : MassTransit.CorrelatedBy<Guid>
{
    public PayslipsGeneratedEvent() : this(Guid.Empty, Guid.Empty) { }
}

/// <summary>Saga → DisbursementConsumer: mark as disbursed and lock (UC-03 Step 19)</summary>
public record DisbursePayrollCommand(Guid CorrelationId, Guid PayrollRunId) : MassTransit.CorrelatedBy<Guid>
{
    public DisbursePayrollCommand() : this(Guid.Empty, Guid.Empty) { }
}

/// <summary>DisbursementConsumer → Saga: disbursement complete — saga ends</summary>
public record PayrollDisbursedEvent(Guid CorrelationId, Guid PayrollRunId, DateTime DisbursedAt) : MassTransit.CorrelatedBy<Guid>
{
    public PayrollDisbursedEvent() : this(Guid.Empty, Guid.Empty, DateTime.MinValue) { }
}

/// <summary>Published when the saga reaches a terminal failure state (compensation complete)</summary>
public record PayrollRunCancelledEvent(Guid CorrelationId, Guid PayrollRunId, string Reason)
{
    public PayrollRunCancelledEvent() : this(Guid.Empty, Guid.Empty, string.Empty) { }
}
