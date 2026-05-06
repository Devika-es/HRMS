using System;
using System.Collections.Generic;

namespace Employee.Application.DTOs;

// ── Employee full detail DTO (GET /api/v1/employees/{id}) ─────────────────────
public class EmployeeDto
{
    public Guid Id { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;

    // Personal
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName => $"{FirstName} {LastName}";
    public DateTime? DateOfBirth { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string? Nationality { get; set; }
    public string? GovernmentIdType { get; set; }
    // GovernmentId value NOT returned in API response (security)

    // Contact
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PersonalEmail { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public string? PinCode { get; set; }

    // Employment
    public string Department { get; set; } = string.Empty;
    public string Designation { get; set; } = string.Empty;
    public string Branch { get; set; } = string.Empty;
    public string? CostCenter { get; set; }
    public string EmploymentType { get; set; } = string.Empty;
    public DateTime JoiningDate { get; set; }
    public DateTime? ProbationEndDate { get; set; }
    public DateTime? ConfirmationDate { get; set; }
    public DateTime? LastWorkingDate { get; set; }

    // Status — FR-EMP-07
    public string Status { get; set; } = string.Empty;

    // Manager
    public Guid? ReportingManagerId { get; set; }
    public string? ReportingManagerName { get; set; }
    public string? ReportingManagerCode { get; set; }

    // Documents
    public string? ProfilePictureUrl { get; set; }

    // Onboarding
    public bool IsOnboardingComplete { get; set; }
    public bool IsOffboardingComplete { get; set; }
    public string? TerminationReason { get; set; }

    // Related
    public List<EmergencyContactDto> EmergencyContacts { get; set; } = new();
    public List<EmploymentHistoryDto> EmploymentHistories { get; set; } = new();
    public List<EmployeeDocumentDto> Documents { get; set; } = new();

    // Audit — FR-EMP-04
    public DateTime CreatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

// ── Paginated list DTO (GET /api/v1/employees) ────────────────────────────────
public class EmployeeListDto
{
    public Guid Id { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string Designation { get; set; } = string.Empty;
    public string Branch { get; set; } = string.Empty;
    public string? CostCenter { get; set; }
    public string EmploymentType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime JoiningDate { get; set; }
    public string? ProfilePictureUrl { get; set; }
    public string? ReportingManagerName { get; set; }
    /// <summary>Employee code of the reporting manager, e.g. EMP-2026-0001</summary>
    public string? ReportingManagerCode { get; set; }
    /// <summary>True when this employee is the org root (self-referencing)</summary>
    public bool IsOrgRoot { get; set; }
}

// ── Org chart node DTO (GET /api/v1/employees/org-chart) — FR-EMP-06 ─────────
public class OrgChartNodeDto
{
    public Guid Id { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Designation { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string? ProfilePictureUrl { get; set; }
    public Guid? ReportingManagerId { get; set; }
}

// ── Emergency contact DTO ─────────────────────────────────────────────────────
public class EmergencyContactDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Relationship { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Email { get; set; }
    public bool IsPrimary { get; set; }
}

// ── Employment history DTO — FR-EMP-09 effective date tracking ────────────────
public class EmploymentHistoryDto
{
    public Guid Id { get; set; }
    public string Department { get; set; } = string.Empty;
    public string Designation { get; set; } = string.Empty;
    public string Branch { get; set; } = string.Empty;
    public string EmploymentType { get; set; } = string.Empty;
    public DateTime EffectiveFrom { get; set; }
    public DateTime? EffectiveTo { get; set; }
    public string? Remarks { get; set; }
}

// ── Document DTO — FR-EMP-05 ──────────────────────────────────────────────────
public class EmployeeDocumentDto
{
    public Guid Id { get; set; }
    public string DocumentType { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string BlobUrl { get; set; } = string.Empty;
    public int Version { get; set; }
    public long FileSizeBytes { get; set; }
    public string? Description { get; set; }
    public DateTime UploadedAt { get; set; }
    public string? UploadedBy { get; set; }
}
