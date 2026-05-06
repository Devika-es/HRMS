using HRMS.Shared.Responses;
using MediatR;
using System;

namespace Workforce.Application.UseCases.Commands.ApplyLeave;

public class ApplyLeaveCommand : IRequest<Result<Guid>>
{
    public Guid EmployeeId { get; set; }
    public string? EmployeeEmail { get; set; }
    public string? ApplicantRole { get; set; }
    public string LeaveType { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? AttachmentFileName { get; set; }
}
