using HRMS.Shared.Responses;
using Identity.Application.Interfaces;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Identity.Application.UseCases.Commands.ActivateUser;

public record ActivateUserCommand(Guid UserId, bool Activate) : IRequest<Result<bool>>;

public class ActivateUserCommandHandler : IRequestHandler<ActivateUserCommand, Result<bool>>
{
    private readonly IAuthService _authService;

    public ActivateUserCommandHandler(IAuthService authService)
    {
        _authService = authService;
    }

    public async Task<Result<bool>> Handle(ActivateUserCommand request, CancellationToken cancellationToken)
    {
        return await _authService.ActivateUserAsync(request.UserId, request.Activate);
    }
}
