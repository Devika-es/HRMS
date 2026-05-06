using FluentAssertions;
using HRMS.Messaging.Events;
using MassTransit;
using MockQueryable.Moq;
using Moq;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Workforce.Application.Interfaces;
using Workforce.Application.UseCases.Attendance.Commands.PunchIn;
using Workforce.Domain.Entities;

namespace WorkforceService.Application.Tests;

[TestFixture]
public class PunchInCommandHandlerTests
{
    private Mock<IWorkforceDbContext> _contextMock;
    private Mock<ICurrentUserService> _currentUserMock;
    private Mock<IPublishEndpoint> _publishMock;
    private PunchInCommandHandler _handler;

    private static readonly Guid UserId = Guid.NewGuid();

    [SetUp]
    public void Setup()
    {
        _contextMock     = new Mock<IWorkforceDbContext>();
        _currentUserMock = new Mock<ICurrentUserService>();
        _publishMock     = new Mock<IPublishEndpoint>();

        _currentUserMock.Setup(u => u.UserId).Returns(UserId.ToString());
        _contextMock.Setup(c => c.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        // Default: no existing attendance records
        var emptyRecords = new List<AttendanceRecord>().AsQueryable().BuildMockDbSet();
        _contextMock.Setup(c => c.AttendanceRecords).Returns(emptyRecords.Object);

        _handler = new PunchInCommandHandler(_contextMock.Object, _currentUserMock.Object, _publishMock.Object);
    }

    [Test]
    public async Task Handle_NoExistingRecord_PunchesInSuccessfully()
    {
        // Act
        var result = await _handler.Handle(new PunchInCommand(), CancellationToken.None);

        // Assert
        result.Success.Should().BeTrue();
        result.Message.Should().Contain("Punched in");
    }

    [Test]
    public async Task Handle_AlreadyPunchedIn_ReturnsFailure()
    {
        // Arrange — existing record with punch-in time today
        var existing = new List<AttendanceRecord>
        {
            new()
            {
                EmployeeId   = UserId,
                Date         = DateTime.UtcNow.Date,
                PunchInTime  = DateTime.UtcNow.AddHours(-2),
                Status       = "InProgress"
            }
        };
        var mockSet = existing.AsQueryable().BuildMockDbSet();
        _contextMock.Setup(c => c.AttendanceRecords).Returns(mockSet.Object);

        // Act
        var result = await _handler.Handle(new PunchInCommand(), CancellationToken.None);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Contain("Already punched in");
    }

    [Test]
    public async Task Handle_NoUserId_ReturnsFailure()
    {
        // Arrange
        _currentUserMock.Setup(u => u.UserId).Returns((string?)null);

        // Act
        var result = await _handler.Handle(new PunchInCommand(), CancellationToken.None);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Contain("identity not found");
    }

    [Test]
    public async Task Handle_ValidPunchIn_PublishesAttendanceMarkedEvent()
    {
        // Act
        await _handler.Handle(new PunchInCommand(), CancellationToken.None);

        // Assert
        _publishMock.Verify(
            p => p.Publish(It.IsAny<AttendanceMarkedEvent>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task Handle_ValidPunchIn_AddsAttendanceRecord()
    {
        // Arrange
        AttendanceRecord? captured = null;
        _contextMock.Setup(c => c.AttendanceRecords.Add(It.IsAny<AttendanceRecord>()))
            .Callback<AttendanceRecord>(r => captured = r);

        // Act
        await _handler.Handle(new PunchInCommand(), CancellationToken.None);

        // Assert
        captured.Should().NotBeNull();
        captured!.EmployeeId.Should().Be(UserId);
        captured.PunchInTime.Should().NotBeNull();
        captured.Status.Should().Be("InProgress");
    }
}
