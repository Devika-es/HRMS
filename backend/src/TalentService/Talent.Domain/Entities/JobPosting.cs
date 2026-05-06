using System;
using System.Collections.Generic;

namespace Talent.Domain.Entities;

public enum JobStatus
{
    Draft,
    Open,
    Closed
}

public class JobPosting
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? RequisitionId { get; set; }
    
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Requirements { get; set; } = string.Empty;
    public string? PreferredSkills { get; set; }
    
    public JobStatus Status { get; set; } = JobStatus.Draft;
    
    public DateTime? PublishedAt { get; set; }
    public DateTime? ClosingDate { get; set; }

    // Navigation
    public virtual JobRequisition? Requisition { get; set; }
    public virtual ICollection<Candidate> Candidates { get; set; } = new List<Candidate>();

    // Audit fields
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
    public bool IsDeleted { get; set; }
}
