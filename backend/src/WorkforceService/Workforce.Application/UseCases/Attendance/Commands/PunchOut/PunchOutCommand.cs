using HRMS.Shared.Responses;
using MediatR;
using System;

namespace Workforce.Application.UseCases.Attendance.Commands.PunchOut;

public record PunchOutCommand : IRequest<Result<Guid>>;
