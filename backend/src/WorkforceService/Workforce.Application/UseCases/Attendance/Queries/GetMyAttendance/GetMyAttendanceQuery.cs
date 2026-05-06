using HRMS.Shared.Responses;
using MediatR;
using System;
using System.Collections.Generic;

namespace Workforce.Application.UseCases.Attendance.Queries.GetMyAttendance;

public record GetMyAttendanceQuery(int Month, int Year) : IRequest<Result<List<AttendanceRecordDto>>>;

public class AttendanceRecordDto
{
    public Guid Id { get; set; }
    public Guid EmployeeId { get; set; }
    public DateTime Date { get; set; }
    public DateTime? PunchInTime { get; set; }
    public DateTime? PunchOutTime { get; set; }
    public string Status { get; set; } = string.Empty;
    public double? TotalHoursWorked { get; set; }
    public string? Remarks { get; set; }
}
