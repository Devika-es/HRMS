using System;

namespace Payroll.Domain.Entities;

public enum ComponentType
{
    Earning,
    Deduction
}

public enum CalculationType
{
    Fixed,
    PercentageOfBasic,
    PercentageOfGross,
    PercentageOfCTC,
    Formula
}

public class SalaryComponent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ComponentType Type { get; set; }
    public CalculationType CalculationType { get; set; }
    public string? Formula { get; set; }
    public bool IsStatutory { get; set; }
    public bool IsActive { get; set; } = true;

    // Audit fields
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
    public bool IsDeleted { get; set; }
}
