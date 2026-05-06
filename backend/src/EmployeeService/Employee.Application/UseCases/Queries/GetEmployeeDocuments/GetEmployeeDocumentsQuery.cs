using Employee.Application.DTOs;
using Employee.Application.Interfaces;
using HRMS.Shared.Responses;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Employee.Application.UseCases.Queries.GetEmployeeDocuments;

public record GetEmployeeDocumentsQuery(Guid EmployeeId) : IRequest<Result<List<EmployeeDocumentDto>>>;

public class GetEmployeeDocumentsQueryHandler : IRequestHandler<GetEmployeeDocumentsQuery, Result<List<EmployeeDocumentDto>>>
{
    private readonly IEmployeeDbContext _context;

    public GetEmployeeDocumentsQueryHandler(IEmployeeDbContext context)
    {
        _context = context;
    }

    public async Task<Result<List<EmployeeDocumentDto>>> Handle(GetEmployeeDocumentsQuery request, CancellationToken cancellationToken)
    {
        var exists = await _context.Employees
            .AnyAsync(e => e.Id == request.EmployeeId, cancellationToken);

        if (!exists)
            return Result<List<EmployeeDocumentDto>>.ReturnFailure("Employee not found.");

        var docs = await _context.EmployeeDocuments
            .Where(d => d.EmployeeId == request.EmployeeId)
            .OrderByDescending(d => d.UploadedAt)
            .Select(d => new EmployeeDocumentDto
            {
                Id = d.Id,
                DocumentType = d.DocumentType,
                FileName = d.FileName,
                Version = d.Version,
                FileSizeBytes = d.FileSizeBytes,
                Description = d.Description,
                UploadedAt = d.UploadedAt,
                UploadedBy = d.UploadedBy,
                // Note: BlobUrl served as SAS URL via storage service in production (1-hr expiry per SRS 5.2)
                BlobUrl = d.BlobUrl
            })
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return Result<List<EmployeeDocumentDto>>.ReturnSuccess(docs);
    }
}
