using FluentAssertions;
using HRMS.Messaging.Events;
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
using Workforce.Application.Interfaces;
using Workforce.Application.UseCases.Leave.Commands.ApproveLeave;
using Workforce.Domain.Entities;

namespace WorkforceService.Application.Tests;

[TestFixture]
public class ApproveLeaveCommandHandlerTests
{
    private Mock<IWorkforceDbContext> _contextMock;
    private Mock<ICurrentUserService> _currentUserMock;
    private Mock<IPublishEndpoint> _publishMock;
    private ApproveLeaveCommandHandler _handler;

    private static readonly Guid EmployeeId  = Guid.NewGuid();
    private static readonly Guid ApproverId  = Guid.NewGuid();
    private static readonly Guid LeaveId     = Guid.NewGuid();

    private LeaveRequest PendingLeaveRequest(string applicantRole = "Employee") => new()
    {
        Id          = LeaveId,
        EmployeeId  = EmployeeId,
        LeaveType   = "Casual",
        StartDate   = DateTime.UtcNow.Date,
        EndDate     = DateTime.UtcNow.Date.AddDays(1),
        Status      = "Pending",
        ApplicantRole = applicantRole
    };

    [SetUp]
    public void Setup()
    {
        _contextMock     = new Mock<IWorkforceDbContext>();
        _currentUserMock = new Mock<ICurrentUserService>();
        _publishMock     = new Mock<IPublishEndpoint>();

        _currentUserMock.Setup(u => u.UserId).Returns(ApproverId.ToString());
        _contextMock.Setup(c => c.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        _handler = new ApproveLeaveCommandHandler(_contextMock.Object, _currentUserMock.Object, _publishMock.Object);
    }

    private void SetupLeaveRequest(LeaveRequest request)
    {
        var leaveList = new List<LeaveRequest> { request }.AsQueryable().BuildMockDbSet();
        _contextMock.Setup(c => c.LeaveRequests).Returns(leaveList.Object);
    }

    private void SetupLeaveBalance(Guid employeeId, string leaveType, int remaining = 10)
    {
        var balance = new LeaveBalance
        {
            EmployeeId   = employeeId,
            LeaveType    = leaveType,
            TotalDays    = 12,
            UsedDays     = 12 - remaining
        };
        var balanceList = new List<LeaveBalance> { balance }.AsQueryable().BuildMockDbSet();
        _contextMock.Setup(c => c.LeaveBalances).Returns(balanceList.Object);
    }

    [Test]
    public async Task Handle_ManagerApprovesEmployeeLeave_ReturnsSuccess()
    {
        // Arrange
        SetupLeaveRequest(PendingLeaveRequest("Employee"));
        SetupLeaveBalance(EmployeeId, "Casual");

        var command = new ApproveLeaveCommand(LeaveId, new List<string> { "Manager" });

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Success.Should().BeTrue();
        result.Message.Should().Contain("approved");
    }

    [Test]
    public async Task Handle_SystemAdminApprovesManagerLeave_ReturnsSuccess()
    {
        // Arrange
        SetupLeaveRequest(PendingLeaveRequest("Manager"));
        SetupLeaveBalance(EmployeeId, "Casual");

        var command = new ApproveLeaveCommand(LeaveId, new List<string> { "SystemAdmin" });

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Success.Should().BeTrue();
    }

    [Test]
    public async Task Handle_ManagerApprovesManagerLeave_ReturnsFailure()
    {
        // Arrange — Manager cannot approve another Manager's leave
        SetupLeaveRequest(PendingLeaveRequest("Manager"));

        var command = new ApproveLeaveCommand(LeaveId, new List<string> { "Manager" });

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Contain("SystemAdmin");
    }

    [Test]
    public async Task Handle_SelfApproval_ReturnsFailure()
    {
        // Arrange — approver is the same as the leave applicant
        _currentUserMock.Setup(u => u.UserId).Returns(EmployeeId.ToString());
        SetupLeaveRequest(PendingLeaveRequest("Employee"));

        var command = new ApproveLeaveCommand(LeaveId, new List<string> { "Manager" });

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Contain("cannot approve your own");
    }

    [Test]
    public async Task Handle_AlreadyApprovedLeave_ReturnsFailure()
    {
        // Arrange
        var leave = PendingLeaveRequest();
        leave.Status = "Approved";
        SetupLeaveRequest(leave);

        var command = new ApproveLeaveCommand(LeaveId, new List<string> { "Manager" });

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Contain("already Approved");
    }

    [Test]
    public async Task Handle_InsufficientBalance_ReturnsFailure()
    {
        // Arrange — only 0 days remaining
        SetupLeaveRequest(PendingLeaveRequest("Employee"));
        SetupLeaveBalance(EmployeeId, "Casual", remaining: 0);

        var command = new ApproveLeaveCommand(LeaveId, new List<string> { "Manager" });

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Contain("Insufficient");
    }

    [Test]
    public async Task Handle_LeaveNotFound_ReturnsFailure()
    {
        // Arrange — empty leave list
        var emptyList = new List<LeaveRequest>().AsQueryable().BuildMockDbSet();
        _contextMock.Setup(c => c.LeaveRequests).Returns(emptyList.Object);

        var command = new ApproveLeaveCommand(Guid.NewGuid(), new List<string> { "Manager" });

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Success.Should().BeFalse();
        result.Message.Should().Contain("not found");
    }

    [Test]
    public async Task Handle_Approval_PublishesLeaveApprovedEvent()
    {
        // Arrange
        SetupLeaveRequest(PendingLeaveRequest("Employee"));
        SetupLeaveBalance(EmployeeId, "Casual");

        var command = new ApproveLeaveCommand(LeaveId, new List<string> { "Manager" });

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        _publishMock.Verify(
            p => p.Publish(It.IsAny<LeaveApprovedEvent>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
