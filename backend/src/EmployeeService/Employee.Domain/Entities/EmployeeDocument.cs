using System;

namespace Employee.Domain.Entities;

/// <summary>
/// Employee document with version history per SRS FR-EMP-05
/// Stored in Azure Blob Storage per SRS Section 6.2
/// </summary>
public class EmployeeDocument
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid EmployeeId { get; set; }
    public virtual EmployeeProfile Employee { get; set; } = null!;

    // Document type: OfferLetter / IdProof / AddressProof / Certificate / Payslip / Other
    public string DocumentType { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;

    // Azure Blob URL — served via SAS URL with 1-hr expiry per SRS Section 5.2
    public string BlobUrl { get; set; } = string.Empty;

    // Version history — FR-EMP-05
    public int Version { get; set; } = 1;

    public long FileSizeBytes { get; set; }
    public string? Description { get; set; }

    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    public string? UploadedBy { get; set; }
}
