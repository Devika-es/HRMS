using FluentAssertions;
using MockQueryable.Moq;
using Moq;
using NUnit.Framework;
using Payroll.Application.Interfaces;
using Payroll.Application.UseCases.PayrollRuns.Commands.ProcessMonthlyPayrollBatch;
using Payroll.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace PayrollService.Application.Tests;

[TestFixture]
public class ProcessMonthlyPayrollBatchCommandHandlerTests
{
    private Mock<IPayrollDbContext> _contextMock;
    private Mock<ISalaryComputationService> _computationMock;
    private Mock<IEmployeeIdentityResolver> _resolverMock;
    private ProcessMonthlyPayrollBatchCommandHandler _handler;

    private static readonly Guid EmployeeId  = Guid.NewGuid();
    private static readonly Guid StructureId = Guid.NewGuid();
    private static readonly Guid InitiatedBy = Guid.NewGuid();

    [SetUp]
    public void Setup()
    {
        _contextMock     = new Mock<IPayrollDbContext>();
        _computationMock = new Mock<ISalaryComputationService>();
        _resolverMock    = new Mock<IEmployeeIdentityResolver>();

        _contextMock.Setup(c => c.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        // Default computation stubs
        _computationMock.Setup(s => s.CalculateGross(It.IsAny<decimal>(), It.IsAny<SalaryStructure>(), It.IsAny<int>(), It.IsAny<int>()))
            .Returns(50000m);
        _computationMock.Setup(s => s.CalculatePF(It.IsAny<decimal>())).Returns(1800m);
        _computationMock.Setup(s => s.CalculateESI(It.IsAny<decimal>())).Returns(375m);
        _computationMock.Setup(s => s.CalculateTDS(It.IsAny<decimal>())).Returns(2500m);

        // Default empty sets
        SetupEmptyContext();

        _handler = new ProcessMonthlyPayrollBatchCommandHandler(
            _contextMock.Object, _computationMock.Object, _resolverMock.Object);
    }

    private void SetupEmptyContext()
    {
        var emptySnapshots = new List<PayrollEmployeeSnapshot>().AsQueryable().BuildMockDbSet();
        _contextMock.Setup(c => c.EmployeeSnapshots).Returns(emptySnapshots.Object);

        var emptyRuns = new List<PayrollRun>().AsQueryable().BuildMockDbSet();
        _contextMock.Setup(c => c.PayrollRuns).Returns(emptyRuns.Object);

        var emptyDetails = new List<EmployeePayrollDetail>().AsQueryable().BuildMockDbSet();
        _contextMock.Setup(c => c.EmployeePayrollDetails).Returns(emptyDetails.Object);

        var emptyAssignments = new List<EmployeeSalaryAssignment>().AsQueryable().BuildMockDbSet();
        _contextMock.Setup(c => c.EmployeeSalaryAssignments).Returns(emptyAssignments.Object);
    }

    private void SetupWithOneEmployee()
    {
        var structure = new SalaryStructure { Id = StructureId, Name = "Standard", IsActive = true };
        var assignments = new List<EmployeeSalaryAssignment>
        {
            new()
            {
                Id = Guid.NewGuid(), EmployeeId = EmployeeId,
                StructureId = StructureId, Structure = structure,
                CTC = 600000m, EffectiveFrom = DateTime.UtcNow.AddMonths(-1),
                IsDeleted = false, EffectiveTo = null
            }
        };
        var assignmentSet = assignments.AsQueryable().BuildMockDbSet();
        _contextMock.Setup(c => c.EmployeeSalaryAssignments).Returns(assignmentSet.Object);

        var snapshots = new List<PayrollEmployeeSnapshot>
        {
            new() { EmployeeId = EmployeeId, EmployeeCode = "EMP-2026-0001", FullName = "Test Employee" }
        };
        var snapshotSet = snapshots.AsQueryable().BuildMockDbSet();
        _contextMock.Setup(c => c.EmployeeSnapshots).Returns(snapshotSet.Object);
    }

    [Test]
    public async Task Handle_WithActiveAssignments_CreatesPayrollRunAndDetails()
    {
        // Arrange
        SetupWithOneEmployee();

        PayrollRun? capturedRun = null;
        _contextMock.Setup(c => c.PayrollRuns.Add(It.IsAny<PayrollRun>()))
            .Callback<PayrollRun>(r => capturedRun = r);

        // Act
        var runId = await _handler.Handle(
            new ProcessMonthlyPayrollBatchCommand("05-2026", "All", InitiatedBy),
            CancellationToken.None);

        // Assert
        runId.Should().NotBe(Guid.Empty);
        capturedRun.Should().NotBeNull();
        capturedRun!.Period.Should().Be("05-2026");
        capturedRun.PayGroup.Should().Be("All");
        capturedRun.EmployeeCount.Should().Be(1);
        capturedRun.TotalGross.Should().Be(50000m);
    }

    [Test]
    public async Task Handle_NoActiveAssignments_CreatesEmptyPayrollRun()
    {
        // Arrange — empty assignments already set in SetupEmptyContext
        PayrollRun? capturedRun = null;
        _contextMock.Setup(c => c.PayrollRuns.Add(It.IsAny<PayrollRun>()))
            .Callback<PayrollRun>(r => capturedRun = r);

        // Act
        await _handler.Handle(
            new ProcessMonthlyPayrollBatchCommand("05-2026", "All", InitiatedBy),
            CancellationToken.None);

        // Assert
        capturedRun!.EmployeeCount.Should().Be(0);
        capturedRun.TotalGross.Should().Be(0);
    }

    [Test]
    public async Task Handle_ComputesNetPayCorrectly()
    {
        // Arrange — gross=50000, PF=1800, ESI=375, TDS=2500 → deductions=4675, net=45325
        SetupWithOneEmployee();

        EmployeePayrollDetail? capturedDetail = null;
        _contextMock.Setup(c => c.EmployeePayrollDetails.Add(It.IsAny<EmployeePayrollDetail>()))
            .Callback<EmployeePayrollDetail>(d => capturedDetail = d);

        // Act
        await _handler.Handle(
            new ProcessMonthlyPayrollBatchCommand("05-2026", "All", InitiatedBy),
            CancellationToken.None);

        // Assert
        capturedDetail.Should().NotBeNull();
        capturedDetail!.GrossSalary.Should().Be(50000m);
        capturedDetail.PFEmployee.Should().Be(1800m);
        capturedDetail.ESIEmployee.Should().Be(375m);
        capturedDetail.TDS.Should().Be(2500m);
        capturedDetail.TotalDeductions.Should().Be(4675m);
        capturedDetail.NetPay.Should().Be(45325m);
    }

    [Test]
    public async Task Handle_SetsPayrollRunStatusToDraft()
    {
        // Arrange
        PayrollRun? capturedRun = null;
        _contextMock.Setup(c => c.PayrollRuns.Add(It.IsAny<PayrollRun>()))
            .Callback<PayrollRun>(r => capturedRun = r);

        // Act
        await _handler.Handle(
            new ProcessMonthlyPayrollBatchCommand("05-2026", "All", InitiatedBy),
            CancellationToken.None);

        // Assert
        capturedRun!.Status.Should().Be(PayrollStatus.Draft);
    }
}
