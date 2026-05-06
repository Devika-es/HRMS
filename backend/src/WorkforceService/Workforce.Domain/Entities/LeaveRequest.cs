using System;

namespace Workforce.Domain.Entities;

public class LeaveRequest
{
    public Guid Id { get; set; } = Guid.NewGuid();
    
    public Guid EmployeeId { get; set; }
    public string? EmployeeEmail { get; set; }
    public string? ApplicantRole { get; set; } // Employee, Manager, etc.
    
    // E.g., "Sick", "Casual", "Earned", "Unpaid"
    public string LeaveType { get; set; } = string.Empty;
    
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    
    public string Reason { get; set; } = string.Empty;
    
    // Pending, Approved, Rejected
    public string Status { get; set; } = "Pending";
    
    public Guid? ApprovedByEmployeeId { get; set; }
    public string? RejectionReason { get; set; }

    // Audit fields
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
    public bool IsDeleted { get; set; }
}
