using Employee.Application.Interfaces;
using Employee.Domain.Entities;
using HRMS.Messaging.Events;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Employee.Application.Consumers;

public class CandidateHiredEventConsumer : IConsumer<CandidateHiredEvent>
{
    private readonly IEmployeeDbContext _context;
    private readonly IPublishEndpoint _publishEndpoint;

    public CandidateHiredEventConsumer(IEmployeeDbContext context, IPublishEndpoint publishEndpoint)
    {
        _context = context;
        _publishEndpoint = publishEndpoint;
    }

    public async Task Consume(ConsumeContext<CandidateHiredEvent> context)
    {
        var message = context.Message;
        var existing = await _context.Employees
            .FirstOrDefaultAsync(e => e.Email == message.Email, context.CancellationToken);

        if (existing is not null) return;

        var year = DateTime.UtcNow.Year;
        var countThisYear = await _context.Employees
            .CountAsync(e => e.CreatedAt.Year == year, context.CancellationToken);

        var employee = new EmployeeProfile
        {
            EmployeeCode = $"EMP-{year}-{(countThisYear + 1):D4}",
            SourceType = EmployeeSourceType.CandidateHire,
            FirstName = message.FirstName,
            LastName = string.IsNullOrWhiteSpace(message.LastName) ? "User" : message.LastName,
            Email = message.Email,
            PersonalEmail = message.Email,
            Phone = string.Empty,
            Department = string.IsNullOrWhiteSpace(message.Department) ? "General" : message.Department,
            Designation = string.IsNullOrWhiteSpace(message.Designation) ? "Employee" : message.Designation,
            Branch = "Head Office",
            EmploymentType = "Full-time",
            Gender = string.Empty,
            JoiningDate = (message.JoiningDate ?? DateTime.UtcNow).Date,
            Status = EmployeeStatus.Active
        };

        _context.Employees.Add(employee);
        await _context.SaveChangesAsync(context.CancellationToken);

        await _publishEndpoint.Publish(
            new EmployeeCreatedEvent(employee.Id, employee.EmployeeCode, employee.FirstName, employee.LastName, employee.Email, employee.Department),
            context.CancellationToken);
    }
}
