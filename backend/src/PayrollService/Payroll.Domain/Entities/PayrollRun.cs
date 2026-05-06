using System;
using System.Collections.Generic;

namespace Payroll.Domain.Entities;

public enum PayrollStatus
{
    Draft,
    UnderReview,
    ApprovedByHR,
    ApprovedByFinance,
    Disbursed,
    Cancelled
}

public class PayrollRun
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Period { get; set; } = string.Empty; // Format: MM-YYYY
    public string PayGroup { get; set; } = "All"; // All Employees, or subset
    public PayrollStatus Status { get; set; } = PayrollStatus.Draft;
    public decimal TotalGross { get; set; }
    public decimal TotalDeductions { get; set; }
    public decimal TotalNet { get; set; }
    public int EmployeeCount { get; set; }
    public Guid? InitiatedBy { get; set; }
    public Guid? ApprovedByHR { get; set; }
    public Guid? ApprovedByFinance { get; set; }
    public DateTime? DisbursedAt { get; set; }

    // Navigation
    public virtual ICollection<EmployeePayrollDetail> Details { get; set; } = new List<EmployeePayrollDetail>();

    // Audit fields
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
    public bool IsDeleted { get; set; }
}
