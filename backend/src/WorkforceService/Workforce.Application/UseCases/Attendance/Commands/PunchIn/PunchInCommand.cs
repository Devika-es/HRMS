using HRMS.Shared.Responses;
using MediatR;
using System;

namespace Workforce.Application.UseCases.Attendance.Commands.PunchIn;

public record PunchInCommand : IRequest<Result<Guid>>;
