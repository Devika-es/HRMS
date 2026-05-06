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
using Talent.Application.UseCases.JobPostings.Commands.CreateJobPosting;
using Talent.Domain.Entities;

namespace TalentService.Application.Tests;

[TestFixture]
public class CreateJobPostingCommandHandlerTests
{
    private Mock<ITalentDbContext> _contextMock;
    private CreateJobPostingCommandHandler _handler;

    [SetUp]
    public void Setup()
    {
        _contextMock = new Mock<ITalentDbContext>();
        _contextMock.Setup(c => c.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var emptyPostings = new List<JobPosting>().AsQueryable().BuildMockDbSet();
        _contextMock.Setup(c => c.JobPostings).Returns(emptyPostings.Object);

        var emptyReqs = new List<JobRequisition>().AsQueryable().BuildMockDbSet();
        _contextMock.Setup(c => c.JobRequisitions).Returns(emptyReqs.Object);

        _handler = new CreateJobPostingCommandHandler(_contextMock.Object);
    }

    [Test]
    public async Task Handle_WithoutRequisition_CreatesOpenJobPosting()
    {
        // Arrange
        var command = new CreateJobPostingCommand(
            RequisitionId:  null,
            Title:          "Backend Engineer",
            Department:     "Engineering",
            Description:    "Build scalable APIs",
            Requirements:   "3+ years .NET",
            PreferredSkills:"Docker, Kubernetes",
            ClosingDate:    DateTime.UtcNow.AddDays(30)
        );

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.JobId.Should().NotBe(Guid.Empty);
        result.Title.Should().Be("Backend Engineer");
        result.Status.Should().Be("Open");
    }

    [Test]
    public async Task Handle_WithRequisition_ApprovesRequisition()
    {
        // Arrange
        var requisitionId = Guid.NewGuid();
        var requisition = new JobRequisition
        {
            Id     = requisitionId,
            Title  = "Backend Engineer",
            Status = RequisitionStatus.Pending
        };

        var reqs = new List<JobRequisition> { requisition }.AsQueryable().BuildMockDbSet();
        // Mock all FindAsync overloads
        reqs.Setup(m => m.FindAsync(It.IsAny<object[]>()))
            .ReturnsAsync(requisition);
        reqs.Setup(m => m.FindAsync(It.IsAny<object?[]>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(requisition);
        _contextMock.Setup(c => c.JobRequisitions).Returns(reqs.Object);

        var command = new CreateJobPostingCommand(
            RequisitionId:  requisitionId,
            Title:          "Backend Engineer",
            Department:     "Engineering",
            Description:    "Build scalable APIs",
            Requirements:   "3+ years .NET",
            PreferredSkills:null,
            ClosingDate:    null
        );

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        requisition.Status.Should().Be(RequisitionStatus.Approved);
    }

    [Test]
    public async Task Handle_ValidCommand_AddsJobPostingToContext()
    {
        // Arrange
        JobPosting? captured = null;
        _contextMock.Setup(c => c.JobPostings.Add(It.IsAny<JobPosting>()))
            .Callback<JobPosting>(p => captured = p);

        var command = new CreateJobPostingCommand(
            null, "Frontend Engineer", "Product", "Build UIs", "React 3+ years", null, null);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        captured.Should().NotBeNull();
        captured!.Title.Should().Be("Frontend Engineer");
        captured.Department.Should().Be("Product");
        captured.Status.Should().Be(JobStatus.Open);
        captured.PublishedAt.Should().NotBeNull();
    }

    [Test]
    public async Task Handle_WithClosingDate_SetsClosingDate()
    {
        // Arrange
        var closingDate = DateTime.UtcNow.AddDays(14);
        JobPosting? captured = null;
        _contextMock.Setup(c => c.JobPostings.Add(It.IsAny<JobPosting>()))
            .Callback<JobPosting>(p => captured = p);

        var command = new CreateJobPostingCommand(
            null, "QA Engineer", "Engineering", "Test software", "Selenium", null, closingDate);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        captured!.ClosingDate.Should().BeCloseTo(closingDate, TimeSpan.FromSeconds(1));
    }
}
