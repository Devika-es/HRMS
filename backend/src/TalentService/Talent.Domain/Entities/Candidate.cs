using System;
using System.Collections.Generic;

namespace Talent.Domain.Entities;

public enum CandidateStage
{
    Applied,
    Screened,
    Interview,
    OfferExtended,
    OfferAccepted,
    OfferDeclined,
    Hired,
    Rejected
}

public class Candidate
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid JobId { get; set; }
    
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public string? SourceChannel { get; set; } // LinkedIn, Indeed, Referral
    public CandidateStage Stage { get; set; } = CandidateStage.Applied;
    public string? CVUrl { get; set; }
    public Guid? OfferId { get; set; }

    // Navigation
    public virtual JobPosting? Job { get; set; }
    public virtual Offer? Offer { get; set; }
    public virtual ICollection<Interview> Interviews { get; set; } = new List<Interview>();

    // Audit fields
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
    public bool IsDeleted { get; set; }
}
