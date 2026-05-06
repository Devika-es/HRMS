using System;

namespace Payroll.Domain.Entities;

/// <summary>
/// Local cache of employee name/code in the Payroll service.
/// Populated by consuming EmployeeCreatedEvent from the message bus.
/// Used to snapshot employee identity into payroll records (FR-PAY-14).
/// </summary>
public class PayrollEmployeeSnapshot
{
    public Guid EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
