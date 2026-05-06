using HRMS.Shared.Responses;
using MediatR;
using System.Collections.Generic;
using Workforce.Domain.Entities;

namespace Workforce.Application.UseCases.Shifts.Queries.GetShifts;

public record GetShiftsQuery : IRequest<Result<List<Shift>>>;
