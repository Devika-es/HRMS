using System;

namespace Workforce.Domain.Entities;

public class LeaveBalance
{
    public Guid Id { get; set; } = Guid.NewGuid();
    
    public Guid EmployeeId { get; set; }
    
    // E.g., "Sick", "Casual", "Earned"
    public string LeaveType { get; set; } = string.Empty;
    
    public int TotalDays { get; set; } = 0;
    public int UsedDays { get; set; } = 0;
    
    public int RemainingDays => TotalDays - UsedDays;
    
    // Audit fields
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}
