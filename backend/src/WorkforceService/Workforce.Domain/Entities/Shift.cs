using System;
using System.Collections.Generic;

namespace Workforce.Domain.Entities;

public class Shift
{
    public Guid Id { get; set; } = Guid.NewGuid();
    
    // E.g., "Morning Shift", "Night Shift", "General"
    public string Name { get; set; } = string.Empty;
    
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    
    // Allowed grace period before marking as late (e.g., 15 minutes)
    public int GracePeriodInMinutes { get; set; } = 15;

    public bool IsActive { get; set; } = true;
    
    public virtual ICollection<AttendanceRecord> AttendanceRecords { get; set; } = new List<AttendanceRecord>();

    // Audit fields
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
    public bool IsDeleted { get; set; }
}
