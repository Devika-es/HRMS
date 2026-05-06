using Employee.Application.Interfaces;
using Employee.Domain.Entities;
using HRMS.Shared.Responses;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Employee.Application.UseCases.Commands.UploadDocument;

/// <summary>
/// Uploads an employee document per SRS FR-EMP-05 (with version history).
/// In production, BlobUrl is provided after storage service upload (Azure Blob).
/// </summary>
public record UploadDocumentCommand(
    Guid EmployeeId,
    string DocumentType,
    string FileName,
    string BlobUrl,
    long FileSizeBytes,
    string? Description) : IRequest<Result<Guid>>;

public class UploadDocumentCommandHandler : IRequestHandler<UploadDocumentCommand, Result<Guid>>
{
    private readonly IEmployeeDbContext _context;

    public UploadDocumentCommandHandler(IEmployeeDbContext context)
    {
        _context = context;
    }

    public async Task<Result<Guid>> Handle(UploadDocumentCommand request, CancellationToken cancellationToken)
    {
        var exists = await _context.Employees
            .AnyAsync(e => e.Id == request.EmployeeId, cancellationToken);

        if (!exists)
            return Result<Guid>.ReturnFailure("Employee not found.");

        // Determine next version for this document type — FR-EMP-05 version history
        var latestVersion = await _context.EmployeeDocuments
            .Where(d => d.EmployeeId == request.EmployeeId && d.DocumentType == request.DocumentType)
            .MaxAsync(d => (int?)d.Version, cancellationToken) ?? 0;

        var document = new EmployeeDocument
        {
            EmployeeId = request.EmployeeId,
            DocumentType = request.DocumentType,
            FileName = request.FileName,
            BlobUrl = request.BlobUrl,
            FileSizeBytes = request.FileSizeBytes,
            Description = request.Description,
            Version = latestVersion + 1
        };

        _context.EmployeeDocuments.Add(document);
        await _context.SaveChangesAsync(cancellationToken);

        return Result<Guid>.ReturnSuccess(document.Id, "Document uploaded successfully.");
    }
}
