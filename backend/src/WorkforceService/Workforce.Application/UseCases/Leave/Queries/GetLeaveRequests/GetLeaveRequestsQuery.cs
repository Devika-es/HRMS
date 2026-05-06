using HRMS.Shared.Responses;
using MediatR;
using System;
using System.Collections.Generic;
using Workforce.Domain.Entities;

namespace Workforce.Application.UseCases.Leave.Queries.GetLeaveRequests;

public record GetLeaveRequestsQuery(
    Guid? EmployeeId,   // null = return all (admin/manager), set = return only that employee's
    bool IsAdmin,       // true = return all requests, false = filter by EmployeeId
    string? Status = null
) : IRequest<Result<List<LeaveRequestDto>>>;

public class LeaveRequestDto
{
    public Guid Id { get; set; }
    public Guid EmployeeId { get; set; }
    public string? EmployeeEmail { get; set; }
    public string? EmployeeName { get; set; }
    public string? EmployeeCode { get; set; }
    public string? Department { get; set; }
    public string LeaveType { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int WorkingDays { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? ApprovedByName { get; set; }
    public string? RejectionReason { get; set; }
    public string? AttachmentFileName { get; set; }
    public string? AttachmentUrl { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? CreatedBy { get; set; }
}
