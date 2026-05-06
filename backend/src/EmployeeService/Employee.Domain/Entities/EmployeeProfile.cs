using System;
using System.Collections.Generic;

namespace Employee.Domain.Entities;

/// <summary>
/// Status lifecycle per SRS FR-EMP-07
/// </summary>
public static class EmployeeStatus
{
    public const string Active = "Active";
    public const string Probation = "Probation";
    public const string NoticePeriod = "NoticePeriod";
    public const string Suspended = "Suspended";
    public const string Resigned = "Resigned";
    public const string Terminated = "Terminated";
    public const string Alumni = "Alumni";

    public static readonly string[] All = [Active, Probation, NoticePeriod, Suspended, Resigned, Terminated, Alumni];
}

public static class EmployeeSourceType
{
    public const string DirectHire = "DirectHire";
    public const string CandidateHire = "CandidateHire";
    public const string ManualEntry = "ManualEntry";
}

/// <summary>
/// Central employee profile per SRS FR-EMP-01 to FR-EMP-10
/// Sensitive field GovernmentId encrypted at application layer (AES-256) per SRS Section 5.2
/// </summary>
public class EmployeeProfile
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid? UserId { get; set; }
    public string SourceType { get; set; } = EmployeeSourceType.DirectHire;

    // FR-EMP-01: Auto-generated, configurable prefix
    public string EmployeeCode { get; set; } = string.Empty;

    // Personal info — FR-EMP-02
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateTime? DateOfBirth { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string? Nationality { get; set; }

    // Government ID — encrypted at rest (AES-256) per SRS Section 5.2
    public string? GovernmentId { get; set; }
    public string? GovernmentIdType { get; set; } // PAN / SSN / NI / Aadhaar

    // Contact — FR-EMP-02
    public string Phone { get; set; } = string.Empty;      // Mobile (primary)
    public string Email { get; set; } = string.Empty;      // Work email
    public string? PersonalEmail { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? PinCode { get; set; }

    // Employment info — FR-EMP-03
    public string Department { get; set; } = string.Empty;
    public string Designation { get; set; } = string.Empty;
    public string Branch { get; set; } = string.Empty;
    public string? CostCenter { get; set; }

    // Full-time / Part-time / Contract / Intern
    public string EmploymentType { get; set; } = string.Empty;

    public DateTime JoiningDate { get; set; }
    public DateTime? ProbationEndDate { get; set; }
    public DateTime? ConfirmationDate { get; set; }
    public DateTime? LastWorkingDate { get; set; }

    // FR-EMP-07: Status lifecycle
    public string Status { get; set; } = EmployeeStatus.Active;

    // Self-referencing org chart — FR-EMP-06
    public Guid? ReportingManagerId { get; set; }
    public virtual EmployeeProfile? ReportingManager { get; set; }
    public virtual ICollection<EmployeeProfile> Subordinates { get; set; } = new List<EmployeeProfile>();

    // Documents — FR-EMP-05
    public string? ProfilePictureUrl { get; set; }
    public virtual ICollection<EmployeeDocument> Documents { get; set; } = new List<EmployeeDocument>();

    // Emergency contacts — FR-EMP-02
    public virtual ICollection<EmergencyContact> EmergencyContacts { get; set; } = new List<EmergencyContact>();

    // Employment history (effective date tracking) — FR-EMP-09
    public virtual ICollection<EmploymentHistory> EmploymentHistories { get; set; } = new List<EmploymentHistory>();

    // Onboarding / Offboarding
    public bool IsOnboardingComplete { get; set; }
    public bool IsOffboardingComplete { get; set; }
    public string? TerminationReason { get; set; }

    // Audit — FR-EMP-04
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
    public bool IsDeleted { get; set; }
}
