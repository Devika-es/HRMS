using HRMS.Shared.Responses;
using Identity.Application.DTOs;
using Identity.Application.Interfaces;
using MediatR;
using System.Threading;
using System.Threading.Tasks;

namespace Identity.Application.UseCases.Queries.GetMe;

public record GetMeQuery(string Email) : IRequest<Result<UserProfileDto>>;

public class GetMeQueryHandler : IRequestHandler<GetMeQuery, Result<UserProfileDto>>
{
    private readonly IAuthService _authService;

    public GetMeQueryHandler(IAuthService authService)
    {
        _authService = authService;
    }

    public async Task<Result<UserProfileDto>> Handle(GetMeQuery request, CancellationToken cancellationToken)
    {
        return await _authService.GetCurrentUserAsync(request.Email);
    }
}
