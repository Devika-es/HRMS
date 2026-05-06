using HRMS.Shared.Responses;
using Identity.Application.Interfaces;
using MediatR;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Identity.Application.UseCases.Commands.AssignRole;

public record AssignRoleCommand(Guid UserId, string RoleName) : IRequest<Result<bool>>;

public class AssignRoleCommandHandler : IRequestHandler<AssignRoleCommand, Result<bool>>
{
    private readonly IAuthService _authService;

    public AssignRoleCommandHandler(IAuthService authService)
    {
        _authService = authService;
    }

    public async Task<Result<bool>> Handle(AssignRoleCommand request, CancellationToken cancellationToken)
    {
        return await _authService.AssignRoleAsync(request.UserId, request.RoleName);
    }
}
