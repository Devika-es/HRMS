using Employee.Application.Interfaces;
using Employee.Domain.Entities;
using HRMS.Shared.Responses;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Employee.Application.UseCases.Commands.ManageEmergencyContacts;

// ── ADD ─────────────────────────────────────────────────────────────────────

public record AddEmergencyContactCommand(
    Guid EmployeeId,
    string FullName,
    string Relationship,
    string Phone,
    string? Email,
    bool IsPrimary) : IRequest<Result<Guid>>;

public class AddEmergencyContactCommandHandler : IRequestHandler<AddEmergencyContactCommand, Result<Guid>>
{
    private readonly IEmployeeDbContext _context;

    public AddEmergencyContactCommandHandler(IEmployeeDbContext context)
    {
        _context = context;
    }

    public async Task<Result<Guid>> Handle(AddEmergencyContactCommand request, CancellationToken cancellationToken)
    {
        var employeeExists = await _context.Employees
            .AnyAsync(e => e.Id == request.EmployeeId, cancellationToken);

        if (!employeeExists)
            return Result<Guid>.ReturnFailure("Employee not found.");

        // If this contact is primary, demote existing primary
        if (request.IsPrimary)
        {
            var existingPrimary = await _context.EmergencyContacts
                .Where(c => c.EmployeeId == request.EmployeeId && c.IsPrimary)
                .ToListAsync(cancellationToken);

            foreach (var c in existingPrimary)
                c.IsPrimary = false;
        }

        var contact = new EmergencyContact
        {
            EmployeeId = request.EmployeeId,
            FullName = request.FullName,
            Relationship = request.Relationship,
            Phone = request.Phone,
            Email = request.Email,
            IsPrimary = request.IsPrimary
        };

        _context.EmergencyContacts.Add(contact);
        await _context.SaveChangesAsync(cancellationToken);

        return Result<Guid>.ReturnSuccess(contact.Id, "Emergency contact added.");
    }
}

// ── REMOVE ───────────────────────────────────────────────────────────────────

public record RemoveEmergencyContactCommand(Guid ContactId) : IRequest<Result<bool>>;

public class RemoveEmergencyContactCommandHandler : IRequestHandler<RemoveEmergencyContactCommand, Result<bool>>
{
    private readonly IEmployeeDbContext _context;

    public RemoveEmergencyContactCommandHandler(IEmployeeDbContext context)
    {
        _context = context;
    }

    public async Task<Result<bool>> Handle(RemoveEmergencyContactCommand request, CancellationToken cancellationToken)
    {
        var contact = await _context.EmergencyContacts
            .FirstOrDefaultAsync(c => c.Id == request.ContactId, cancellationToken);

        if (contact is null)
            return Result<bool>.ReturnFailure("Emergency contact not found.");

        _context.EmergencyContacts.Remove(contact);
        await _context.SaveChangesAsync(cancellationToken);

        return Result<bool>.ReturnSuccess(true, "Emergency contact removed.");
    }
}
