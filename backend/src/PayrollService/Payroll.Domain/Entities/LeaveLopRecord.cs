using System;

namespace Payroll.Domain.Entities;

/// <summary>
/// Stores leave-based Loss of Pay (LOP) records per employee per payroll period.
/// Casual and Unpaid leaves both result in salary deduction.
/// Populated by LeaveApprovedEventConsumer when Workforce approves a leave.
/// Read by PayrollComputationConsumer during salary calculation.
/// </summary>
public class LeaveLopRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid EmployeeId { get; set; }

    // Format: MM-YYYY  e.g. "04-2026"
    public string Period { get; set; } = string.Empty;

    public Guid LeaveRequestId { get; set; }

    // Sick / Casual / Earned / Unpaid
    public string LeaveType { get; set; } = string.Empty;

    public int LopDays { get; set; }

    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
