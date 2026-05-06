using FluentAssertions;
using HRMS.Shared.Responses;
using Identity.Application.DTOs;
using Identity.Application.Interfaces;
using Identity.Application.UseCases.Commands.Register;
using MassTransit;
using Moq;
using NUnit.Framework;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Identity.Application.Tests.UseCases.Commands;

[TestFixture]
public class RegisterCommandHandlerTests
{
    private Mock<IAuthService> _authServiceMock;
    private Mock<IPublishEndpoint> _publishMock;
    private RegisterCommandHandler _handler;

    [SetUp]
    public void Setup()
    {
        _authServiceMock = new Mock<IAuthService>();
        _publishMock     = new Mock<IPublishEndpoint>();
        _handler = new RegisterCommandHandler(_authServiceMock.Object, _publishMock.Object);
    }

    [Test]
    public async Task Handle_ValidRequest_PassesCorrectParametersToAuthService()
    {
        // Arrange
        var command = new RegisterCommand(
            FirstName: "Arjun",
            LastName:  "Krishnamurthy",
            Email:     "arjun.krishnamurthy@peoplecore.in",
            Password:  "Arjun$Kr!shna@2024#SA"
        );

        RegisterDto? capturedDto = null;
        var token = new TokenDto("access", "refresh", DateTime.UtcNow.AddMinutes(15));
        _authServiceMock.Setup(s => s.RegisterAsync(It.IsAny<RegisterDto>()))
            .Callback<RegisterDto>(dto => capturedDto = dto)
            .ReturnsAsync(Result<AuthResponseDto>.ReturnSuccess(
                new AuthResponseDto(Guid.NewGuid(), command.Email, command.FirstName, command.LastName, null, new[] { "Candidate" }, token)));

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        capturedDto.Should().NotBeNull();
        capturedDto!.Email.Should().Be(command.Email);
        capturedDto!.Password.Should().Be(command.Password);
        capturedDto!.FirstName.Should().Be(command.FirstName);
        capturedDto!.LastName.Should().Be(command.LastName);
    }

    [Test]
    public async Task Handle_SuccessfulRegistration_PublishesUserRegisteredEvent()
    {
        // Arrange
        var command = new RegisterCommand("Jane", "Smith", "jane@test.com", "Pass@123");
        var token = new TokenDto("access", "refresh", DateTime.UtcNow.AddMinutes(15));
        _authServiceMock.Setup(s => s.RegisterAsync(It.IsAny<RegisterDto>()))
            .ReturnsAsync(Result<AuthResponseDto>.ReturnSuccess(
                new AuthResponseDto(Guid.NewGuid(), command.Email, command.FirstName, command.LastName, null, new[] { "Candidate" }, token)));

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        _publishMock.Verify(
            p => p.Publish(It.IsAny<HRMS.Messaging.Events.UserRegisteredEvent>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task Handle_FailedRegistration_DoesNotPublishEvent()
    {
        // Arrange
        var command = new RegisterCommand("Jane", "Smith", "jane@test.com", "Pass@123");
        _authServiceMock.Setup(s => s.RegisterAsync(It.IsAny<RegisterDto>()))
            .ReturnsAsync(Result<AuthResponseDto>.ReturnFailure("Email already exists."));

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        _publishMock.Verify(
            p => p.Publish(It.IsAny<HRMS.Messaging.Events.UserRegisteredEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
