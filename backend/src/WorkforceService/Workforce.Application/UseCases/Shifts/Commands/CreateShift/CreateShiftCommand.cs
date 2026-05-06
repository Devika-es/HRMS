using HRMS.Shared.Responses;
using MediatR;
using System;

namespace Workforce.Application.UseCases.Shifts.Commands.CreateShift;

public record CreateShiftCommand(string Name, TimeSpan StartTime, TimeSpan EndTime, int GracePeriodInMinutes = 15) : IRequest<Result<Guid>>;
