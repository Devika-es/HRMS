using HRMS.Shared.Responses;
using MediatR;
using System;
using System.Collections.Generic;

namespace Workforce.Application.UseCases.Leave.Commands.RejectLeave;

public record RejectLeaveCommand(Guid LeaveRequestId, string Reason, List<string> ApproverRoles) : IRequest<Result<bool>>;
