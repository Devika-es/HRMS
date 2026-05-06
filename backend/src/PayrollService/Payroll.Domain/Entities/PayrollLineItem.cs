using System;

namespace Payroll.Domain.Entities;

public class PayrollLineItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid DetailId { get; set; }
    public Guid ComponentId { get; set; }
    public decimal Amount { get; set; }
    public ComponentType Type { get; set; }

    // Navigation
    public virtual EmployeePayrollDetail? Detail { get; set; }
    public virtual SalaryComponent? Component { get; set; }

    // Audit fields
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool IsDeleted { get; set; }
}
