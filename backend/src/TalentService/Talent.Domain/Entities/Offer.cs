using System;

namespace Talent.Domain.Entities;

public enum OfferStatus
{
    Draft,
    Approved,
    Extended,
    Accepted,
    Declined,
    Cancelled
}

public class Offer
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid JobId { get; set; }
    public Guid CandidateId { get; set; }
    
    public decimal OfferedCTC { get; set; }
    public DateTime JoiningDate { get; set; }
    public DateTime ExpiryDate { get; set; }
    
    public string? OfferLetterUrl { get; set; }
    public OfferStatus Status { get; set; } = OfferStatus.Draft;
    public DateTime? SignedAt { get; set; }
    public string? DocuSignEnvelopeId { get; set; }

    // Audit fields
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
    public bool IsDeleted { get; set; }
}
