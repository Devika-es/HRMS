using System;

namespace Workforce.Domain.Entities;

public class AttendanceRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    
    public Guid EmployeeId { get; set; }
    
    public DateTime Date { get; set; }
    
    public DateTime? PunchInTime { get; set; }
    public DateTime? PunchOutTime { get; set; }
    
    // Present, Absent, Late, HalfDay
    public string Status { get; set; } = string.Empty;
    
    // The designated shift the employee was supposed to follow on this date
    public Guid? ShiftId { get; set; }
    public virtual Shift? Shift { get; set; }
    
    // Calculated total working hours
    public TimeSpan? TotalHours { get; set; }

    public string? Remarks { get; set; }

    // Audit fields
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
    public bool IsDeleted { get; set; }
}
