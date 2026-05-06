using System;

namespace Payroll.Domain.Entities;

public class EmployeeSalaryAssignment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EmployeeId { get; set; }
    public Guid StructureId { get; set; }
    public decimal CTC { get; set; }
    public DateTime EffectiveFrom { get; set; }
    public DateTime? EffectiveTo { get; set; }
    public Guid? RevisedBy { get; set; }
    public string? RevisionReason { get; set; }

    // Navigation (Optional if using simple IDs for microservices)
    public virtual SalaryStructure? Structure { get; set; }

    // Audit fields
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public bool IsDeleted { get; set; }
}
