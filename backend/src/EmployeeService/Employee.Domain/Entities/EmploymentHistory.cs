using System;

namespace Employee.Domain.Entities;

public class EmploymentHistory
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EmployeeId { get; set; }
    public virtual EmployeeProfile Employee { get; set; } = null!;

    public string Department { get; set; } = string.Empty;
    public string Designation { get; set; } = string.Empty;
    public string Branch { get; set; } = string.Empty;
    public string EmploymentType { get; set; } = string.Empty;

    public DateTime EffectiveFrom { get; set; }
    public DateTime? EffectiveTo { get; set; }

    public string? Remarks { get; set; }
    public string? ChangedBy { get; set; }
    public DateTime RecordedAt { get; set; } = DateTime.UtcNow;
}
