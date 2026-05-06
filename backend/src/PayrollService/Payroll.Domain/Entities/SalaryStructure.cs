using System;
using System.Collections.Generic;

namespace Payroll.Domain.Entities;

public class SalaryStructure
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public Guid GradeId { get; set; } 
    public DateTime EffectiveFrom { get; set; }
    public bool IsActive { get; set; } = true;

    // JSON mapping of component IDs to their fixed amounts or percentages if overridden
    public string? ComponentMappings { get; set; } // Store as JSON for flexibility

    // Audit fields
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
    public bool IsDeleted { get; set; }
}
