using HRMS.Shared.Responses;
using MediatR;
using System;

namespace Workforce.Application.UseCases.Leave.Commands.CancelLeave;

public record CancelLeaveCommand(Guid LeaveRequestId) : IRequest<Result<bool>>;
