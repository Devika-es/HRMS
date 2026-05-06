using HRMS.Shared.Responses;
using Identity.Application.DTOs;
using Identity.Application.Interfaces;
using MediatR;
using System.Threading;
using System.Threading.Tasks;

namespace Identity.Application.UseCases.Commands.ForgotPassword;

public record ForgotPasswordCommand(ForgotPasswordDto Request) : IRequest<Result<ForgotPasswordResponseDto>>;

public class ForgotPasswordCommandHandler : IRequestHandler<ForgotPasswordCommand, Result<ForgotPasswordResponseDto>>
{
    private readonly IAuthService _authService;

    public ForgotPasswordCommandHandler(IAuthService authService)
    {
        _authService = authService;
    }

    public async Task<Result<ForgotPasswordResponseDto>> Handle(ForgotPasswordCommand request, CancellationToken cancellationToken)
    {
        return await _authService.ForgotPasswordAsync(request.Request);
    }
}
