using System;

namespace Talent.Domain.Entities;

public enum RequisitionStatus
{
    Pending,
    Approved,
    Rejected,
    Closed
}

public class JobRequisition
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = string.Empty;
    public Guid DepartmentId { get; set; }
    public Guid ReportingManagerId { get; set; }
    public decimal CTCRangeLow { get; set; }
    public decimal CTCRangeHigh { get; set; }
    public int HeadCount { get; set; }
    public RequisitionStatus Status { get; set; } = RequisitionStatus.Pending;
    public DateTime? OpenedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public string? Description { get; set; }
    public string? RequiredSkills { get; set; }

    // Audit fields
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
    public bool IsDeleted { get; set; }
}
