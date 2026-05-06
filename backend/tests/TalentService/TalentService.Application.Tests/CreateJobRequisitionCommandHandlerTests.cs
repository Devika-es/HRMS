using FluentAssertions;
using MockQueryable.Moq;
using Moq;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Talent.Application.Interfaces;
using Talent.Application.UseCases.Requisitions.Commands.CreateJobRequisition;
using Talent.Domain.Entities;

namespace TalentService.Application.Tests;

[TestFixture]
public class CreateJobRequisitionCommandHandlerTests
{
    private Mock<ITalentDbContext> _contextMock;
    private CreateJobRequisitionCommandHandler _handler;

    private static readonly Guid DeptId      = Guid.NewGuid();
    private static readonly Guid ManagerId   = Guid.NewGuid();

    private static CreateJobRequisitionCommand ValidCommand() => new(
        Title:             "Senior .NET Developer",
        DepartmentId:      DeptId,
        ReportingManagerId:ManagerId,
        CTCRangeLow:       600000m,
        CTCRangeHigh:      1200000m,
        HeadCount:         2,
        Description:       "Looking for experienced .NET developer"
    );

    [SetUp]
    public void Setup()
    {
        _contextMock = new Mock<ITalentDbContext>();
        _contextMock.Setup(c => c.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var emptyReqs = new List<JobRequisition>().AsQueryable().BuildMockDbSet();
        _contextMock.Setup(c => c.JobRequisitions).Returns(emptyReqs.Object);

        _handler = new CreateJobRequisitionCommandHandler(_contextMock.Object);
    }

    [Test]
    public async Task Handle_ValidCommand_ReturnsRequisitionCreatedResponse()
    {
        // Act
        var result = await _handler.Handle(ValidCommand(), CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.RequisitionId.Should().NotBe(Guid.Empty);
        result.Title.Should().Be("Senior .NET Developer");
        result.Status.Should().Be("Pending");
    }

    [Test]
    public async Task Handle_ValidCommand_AddsRequisitionToContext()
    {
        // Arrange
        JobRequisition? captured = null;
        _contextMock.Setup(c => c.JobRequisitions.Add(It.IsAny<JobRequisition>()))
            .Callback<JobRequisition>(r => captured = r);

        // Act
        await _handler.Handle(ValidCommand(), CancellationToken.None);

        // Assert
        captured.Should().NotBeNull();
        captured!.Title.Should().Be("Senior .NET Developer");
        captured.HeadCount.Should().Be(2);
        captured.CTCRangeLow.Should().Be(600000m);
        captured.CTCRangeHigh.Should().Be(1200000m);
        captured.DepartmentId.Should().Be(DeptId);
        captured.ReportingManagerId.Should().Be(ManagerId);
    }

    [Test]
    public async Task Handle_ValidCommand_StatusIsPending()
    {
        // Arrange
        JobRequisition? captured = null;
        _contextMock.Setup(c => c.JobRequisitions.Add(It.IsAny<JobRequisition>()))
            .Callback<JobRequisition>(r => captured = r);

        // Act
        await _handler.Handle(ValidCommand(), CancellationToken.None);

        // Assert
        captured!.Status.Should().Be(RequisitionStatus.Pending);
    }

    [Test]
    public async Task Handle_ValidCommand_CallsSaveChanges()
    {
        // Act
        await _handler.Handle(ValidCommand(), CancellationToken.None);

        // Assert
        _contextMock.Verify(c => c.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
