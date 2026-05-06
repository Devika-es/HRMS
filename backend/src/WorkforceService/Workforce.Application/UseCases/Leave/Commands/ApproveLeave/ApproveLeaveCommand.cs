using HRMS.Shared.Responses;
using MediatR;
using System;
using System.Collections.Generic;

namespace Workforce.Application.UseCases.Leave.Commands.ApproveLeave;

public record ApproveLeaveCommand(Guid LeaveRequestId, List<string> ApproverRoles) : IRequest<Result<bool>>;
