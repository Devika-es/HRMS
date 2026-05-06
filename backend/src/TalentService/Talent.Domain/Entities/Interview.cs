using System;

namespace Talent.Domain.Entities;

public enum InterviewStatus
{
    Scheduled,
    Completed,
    Cancelled,
    NoShow
}

public class Interview
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CandidateId { get; set; }
    public string Type { get; set; } = string.Empty; // Screen, Technical, HR
    public DateTime ScheduledAt { get; set; }
    public Guid? InterviewerId { get; set; }
    public string? Scorecard { get; set; } // Store as JSON for flexible scoring
    public InterviewStatus Status { get; set; } = InterviewStatus.Scheduled;
    public string? Feedback { get; set; }

    // Navigation
    public virtual Candidate? Candidate { get; set; }

    // Audit fields
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public bool IsDeleted { get; set; }
}
