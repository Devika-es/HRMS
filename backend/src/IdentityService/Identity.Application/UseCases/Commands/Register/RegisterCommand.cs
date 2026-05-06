using HRMS.Messaging.Events;
using HRMS.Shared.Responses;
using Identity.Application.DTOs;
using Identity.Application.Interfaces;
using MassTransit;
using MediatR;
using System.Threading;
using System.Threading.Tasks;

namespace Identity.Application.UseCases.Commands.Register;

public record RegisterCommand(string FirstName, string LastName, string Email, string Password, string? PhoneNumber = null) : IRequest<Result<AuthResponseDto>>;

public class RegisterCommandHandler : IRequestHandler<RegisterCommand, Result<AuthResponseDto>>
{
    private readonly IAuthService _authService;
    private readonly IPublishEndpoint _publishEndpoint;

    public RegisterCommandHandler(IAuthService authService, IPublishEndpoint publishEndpoint)
    {
        _authService = authService;
        _publishEndpoint = publishEndpoint;
    }

    public async Task<Result<AuthResponseDto>> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        var dto = new RegisterDto(request.Email, request.Password, request.FirstName, request.LastName, request.PhoneNumber);
        var result = await _authService.RegisterAsync(dto);

        if (result.Success && result.Data != null)
        {
            await _publishEndpoint.Publish(
                new UserRegisteredEvent(result.Data.Id, request.Email, request.FirstName, request.LastName),
                cancellationToken);
        }

        return result;
    }
}
