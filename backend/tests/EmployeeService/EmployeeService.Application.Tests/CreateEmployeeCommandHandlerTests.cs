using Employee.Application.Interfaces;
using Employee.Application.UseCases.Commands.CreateEmployee;
using Employee.Domain.Entities;
using FluentAssertions;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using MockQueryable.Moq;
using Moq;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace EmployeeService.Application.Tests;

[TestFixture]
public class CreateEmployeeCommandHandlerTests
{
    private Mock<IEmployeeDbContext> _contextMock;
    private Mock<IPublishEndpoint> _publishMock;
    private CreateEmployeeCommandHandler _handler;

    private static CreateEmployeeCommand ValidCommand(string email = "john.doe@test.com") =>
        new(
            FirstName: "John",
            LastName: "Doe",
            Email: email,
            Phone: "9876543210",
            Department: "Engineering",
            Designation: "Software Engineer",
            Branch: "HQ",
            EmploymentType: "Full-time",
            Gender: "Male",
            JoiningDate: DateTime.UtcNow.Date,
            DateOfBirth: null,
            ProbationEndDate: null,
            ReportingManagerId: null,
            CostCenter: null,
            Address: null,
            City: null,
            State: null,
            PinCode: null,
            Nationality: null,
            PersonalEmail: null,
            GovernmentId: null,
            GovernmentIdType: null
        );

    [SetUp]
    public void Setup()
    {
        _contextMock = new Mock<IEmployeeDbContext>();
        _publishMock = new Mock<IPublishEndpoint>();

        // Default: empty employee list
        var emptyEmployees = new List<EmployeeProfile>().AsQueryable().BuildMockDbSet();
        _contextMock.Setup(c => c.Employees).Returns(emptyEmployees.Object);
        _contextMock.Setup(c => c.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        _handler = new CreateEmployeeCommandHandler(_contextMock.Object, _publishMock.Object);
    }

    [Test]
    public async Task Handle_ValidCommand_CreatesEmployeeAndReturnsSuccess()
    {
        // Act
        var result = await _handler.Handle(ValidCommand(), CancellationToken.None);

        // Assert
        result.Success.Should().BeTrue();
        result.Data.Should().NotBeNull();
        result.Data!.EmployeeCode.Should().StartWith("EMP-");
        result.Data.SuggestedWorkEmail.Should().Be("john.doe@company.com");
    }

    [Test]
    public async Task Handle_DuplicateEmail_ReturnsFailure()
    {
        // Arrange — existing employee with same email
        var existing = new List<EmployeeProfile>
        {
            new() { Id = Guid.NewGuid(), Email = "john.doe@test.com", EmployeeCode = "EMP-2026-0001" }
        };
        var mockSet = existing.AsQueryable().BuildMockDbSet();
        _contextMock.Setup(c => c.Employees).Returns(mockSet.Object);

        // Act
        var result = await _handler.Handle(ValidCommand("john.doe@test.com"), CancellationToken.None);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Contain("email already exists");
    }

    [Test]
    public async Task Handle_CandidateSourceType_ReturnsFailure()
    {
        // Arrange
        var command = ValidCommand() with { SourceType = "Candidate" };

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Contain("Hired stage");
    }

    [Test]
    public async Task Handle_WithProbationEndDate_SetsProbationStatus()
    {
        // Arrange
        var command = ValidCommand() with { ProbationEndDate = DateTime.UtcNow.AddMonths(3) };
        EmployeeProfile? capturedEmployee = null;
        _contextMock.Setup(c => c.Employees.Add(It.IsAny<EmployeeProfile>()))
            .Callback<EmployeeProfile>(e => capturedEmployee = e);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Success.Should().BeTrue();
        capturedEmployee.Should().NotBeNull();
        capturedEmployee!.Status.Should().Be(EmployeeStatus.Probation);
    }

    [Test]
    public async Task Handle_WithoutProbationEndDate_SetsActiveStatus()
    {
        // Arrange
        EmployeeProfile? capturedEmployee = null;
        _contextMock.Setup(c => c.Employees.Add(It.IsAny<EmployeeProfile>()))
            .Callback<EmployeeProfile>(e => capturedEmployee = e);

        // Act
        var result = await _handler.Handle(ValidCommand(), CancellationToken.None);

        // Assert
        result.Success.Should().BeTrue();
        capturedEmployee!.Status.Should().Be(EmployeeStatus.Active);
    }

    [Test]
    public async Task Handle_InvalidReportingManager_ReturnsFailure()
    {
        // Arrange — manager ID that doesn't exist
        var command = ValidCommand() with { ReportingManagerId = Guid.NewGuid() };

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Contain("Reporting manager not found");
    }

    [Test]
    public async Task Handle_ValidCommand_PublishesEmployeeCreatedEvent()
    {
        // Act
        await _handler.Handle(ValidCommand(), CancellationToken.None);

        // Assert
        _publishMock.Verify(
            p => p.Publish(It.IsAny<HRMS.Messaging.Events.EmployeeCreatedEvent>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task Handle_DuplicateUserId_ReturnsFailure()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var existing = new List<EmployeeProfile>
        {
            new() { Id = Guid.NewGuid(), Email = "other@test.com", UserId = userId, EmployeeCode = "EMP-2026-0001" }
        };
        var mockSet = existing.AsQueryable().BuildMockDbSet();
        _contextMock.Setup(c => c.Employees).Returns(mockSet.Object);

        var command = ValidCommand("new@test.com") with { UserId = userId };

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Contain("already exists for this user");
    }
}
