using System;
using System.Collections.Generic;

namespace Payroll.Domain.Entities;

public class EmployeePayrollDetail
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RunId { get; set; }
    public Guid EmployeeId { get; set; }
    
    public decimal GrossSalary { get; set; }
    public decimal TotalDeductions { get; set; }
    public decimal NetPay { get; set; }
    
    public int LOPDays { get; set; }
    
    // Statutory breakdowns
    public decimal PFEmployee { get; set; }
    public decimal PFEmployer { get; set; }
    public decimal ESIEmployee { get; set; }
    public decimal ESIEmployer { get; set; }
    public decimal TDS { get; set; }
    
    public decimal LoanDeduction { get; set; }
    public decimal ReimbursementTotal { get; set; }
    
    public string? PayslipUrl { get; set; }

    // ── Snapshot fields — denormalized at computation time (FR-PAY-14 audit) ──
    /// <summary>Employee code at the time of payroll computation (e.g. EMP-2026-0001)</summary>
    public string? EmployeeCode { get; set; }
    /// <summary>Employee full name at the time of payroll computation</summary>
    public string? EmployeeFullName { get; set; }

    // Navigation
    public virtual PayrollRun? Run { get; set; }
    public virtual ICollection<PayrollLineItem> LineItems { get; set; } = new List<PayrollLineItem>();

    // Audit fields
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public bool IsDeleted { get; set; }
}
