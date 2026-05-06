using FluentAssertions;
using HRMS.Shared.Responses;
using Identity.Application.DTOs;
using Identity.Application.Interfaces;
using Identity.Application.UseCases.Commands.Login;
using Moq;
using NUnit.Framework;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Identity.Application.Tests.UseCases.Commands;

[TestFixture]
public class LoginCommandHandlerTests
{
    private Mock<IAuthService> _authServiceMock;
    private LoginCommandHandler _handler;

    [SetUp]
    public void Setup()
    {
        _authServiceMock = new Mock<IAuthService>();
        _handler = new LoginCommandHandler(_authServiceMock.Object);
    }

    [Test]
    public async Task Handle_ValidCredentials_ReturnsSuccess()
    {
        // Arrange
        var command = new LoginCommand("test@test.com", "Password123!");
        var expectedResponse = new AuthResponseDto(Guid.NewGuid(), "test@test.com", "John", "Doe", null, new[] { "Employee" }, new TokenDto("access", "refresh", DateTime.UtcNow.AddMinutes(15)));
        
        _authServiceMock.Setup(s => s.LoginAsync(It.IsAny<LoginDto>()))
            .ReturnsAsync(Result<AuthResponseDto>.ReturnSuccess(expectedResponse));

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Success.Should().BeTrue();
        result.Data.Should().BeEquivalentTo(expectedResponse);
    }

    [Test]
    public async Task Handle_InvalidCredentials_ReturnsFailure()
    {
        // Arrange
        var command = new LoginCommand("wrong@test.com", "wrongpass");
        
        _authServiceMock.Setup(s => s.LoginAsync(It.IsAny<LoginDto>()))
            .ReturnsAsync(Result<AuthResponseDto>.ReturnFailure("Invalid credentials."));

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Be("Invalid credentials.");
    }
}
