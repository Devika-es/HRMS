using HRMS.Shared.Responses;
using Identity.Application.Interfaces;
using MediatR;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Identity.Application.UseCases.Queries.GetRoles;

public record GetRolesQuery : IRequest<Result<List<string>>>;

public class GetRolesQueryHandler : IRequestHandler<GetRolesQuery, Result<List<string>>>
{
    private readonly IAuthService _authService;

    public GetRolesQueryHandler(IAuthService authService)
    {
        _authService = authService;
    }

    public async Task<Result<List<string>>> Handle(GetRolesQuery request, CancellationToken cancellationToken)
    {
        return await _authService.GetRolesAsync();
    }
}
