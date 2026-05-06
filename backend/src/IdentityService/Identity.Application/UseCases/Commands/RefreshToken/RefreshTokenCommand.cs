using HRMS.Shared.Responses;
using Identity.Application.DTOs;
using Identity.Application.Interfaces;
using MediatR;
using System.Threading;
using System.Threading.Tasks;

namespace Identity.Application.UseCases.Commands.RefreshToken;

public record RefreshTokenCommand(string Token) : IRequest<Result<TokenDto>>;

public class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, Result<TokenDto>>
{
    private readonly IAuthService _authService;

    public RefreshTokenCommandHandler(IAuthService authService)
    {
        _authService = authService;
    }

    public async Task<Result<TokenDto>> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        return await _authService.RefreshTokenAsync(request.Token);
    }
}
