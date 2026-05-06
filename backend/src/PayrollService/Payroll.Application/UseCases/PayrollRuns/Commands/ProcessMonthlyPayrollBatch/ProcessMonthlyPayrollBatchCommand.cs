using MediatR;
using Payroll.Application.Interfaces;
using Payroll.Domain.Entities;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;
using Microsoft.EntityFrameworkCore;

namespace Payroll.Application.UseCases.PayrollRuns.Commands.ProcessMonthlyPayrollBatch;

public record ProcessMonthlyPayrollBatchCommand(
    string Period, // MM-YYYY
    string PayGroup,
    Guid InitiatedBy
) : IRequest<Guid>;

public class ProcessMonthlyPayrollBatchCommandHandler : IRequestHandler<ProcessMonthlyPayrollBatchCommand, Guid>
{
    private readonly IPayrollDbContext _context;
    private readonly ISalaryComputationService _computationService;
    private readonly IEmployeeIdentityResolver _employeeIdentityResolver;

    public ProcessMonthlyPayrollBatchCommandHandler(
        IPayrollDbContext context,
        ISalaryComputationService computationService,
        IEmployeeIdentityResolver employeeIdentityResolver)
    {
        _context = context;
        _computationService = computationService;
        _employeeIdentityResolver = employeeIdentityResolver;
    }

    public async Task<Guid> Handle(ProcessMonthlyPayrollBatchCommand request, CancellationToken cancellationToken)
    {
        // 1. Create the PayrollRun record
        var payrollRun = new PayrollRun
        {
            Period = request.Period,
            PayGroup = request.PayGroup,
            Status = PayrollStatus.Draft,
            InitiatedBy = request.InitiatedBy
        };

        _context.PayrollRuns.Add(payrollRun);
        await _context.SaveChangesAsync(cancellationToken);

        // 2. Fetch all active employee salary assignments
        var assignments = await _context.EmployeeSalaryAssignments
            .Include(a => a.Structure)
            .Where(a => a.IsDeleted == false && a.EffectiveTo == null)
            .ToListAsync(cancellationToken);

        await EnsureEmployeeSnapshotsAsync(
            assignments.Select(a => a.EmployeeId).Distinct().ToList(),
            cancellationToken);

        var employeeIds = assignments.Select(a => a.EmployeeId).Distinct().ToList();
        var snapshotsByEmployeeId = await _context.EmployeeSnapshots
            .Where(s => employeeIds.Contains(s.EmployeeId))
            .ToDictionaryAsync(s => s.EmployeeId, cancellationToken);

        // TODO: In a real microservices scenario, fetch attendance data (LOP days) from Workforce Service
        // For now, we'll assume LOP = 0 unless we have a repository link.
        int lopDays = 0; 
        int workingDays = 22; // Typical working days in a month

        foreach (var assignment in assignments)
        {
            snapshotsByEmployeeId.TryGetValue(assignment.EmployeeId, out var snapshot);

            // 3. Compute Gross, Deductions, and Net for the employee
            var computation = _computationService.CalculateGross(assignment.CTC, assignment.Structure!, lopDays, workingDays);
            
            var detail = new EmployeePayrollDetail
            {
                RunId = payrollRun.Id,
                EmployeeId = assignment.EmployeeId,
                EmployeeCode = snapshot?.EmployeeCode,
                EmployeeFullName = snapshot?.FullName,
                GrossSalary = computation, // Logic simplified for the example handler
                LOPDays = lopDays,
                PFEmployee = _computationService.CalculatePF(computation * 0.4m), // Basic as 40% of gross
                ESIEmployee = _computationService.CalculateESI(computation),
                TDS = _computationService.CalculateTDS(computation * 12), // simple annualized calc 
                NetPay = 0 // to be calculated below
            };

            detail.TotalDeductions = detail.PFEmployee + detail.ESIEmployee + detail.TDS;
            detail.NetPay = detail.GrossSalary - detail.TotalDeductions;

            payrollRun.TotalGross += detail.GrossSalary;
            payrollRun.TotalDeductions += detail.TotalDeductions;
            payrollRun.TotalNet += detail.NetPay;
            payrollRun.EmployeeCount++;

            _context.EmployeePayrollDetails.Add(detail);
        }

        await _context.SaveChangesAsync(cancellationToken);
        return payrollRun.Id;
    }

    private async Task EnsureEmployeeSnapshotsAsync(
        IReadOnlyCollection<Guid> employeeIds,
        CancellationToken cancellationToken)
    {
        if (employeeIds.Count == 0) return;

        var existingIds = await _context.EmployeeSnapshots
            .Where(s => employeeIds.Contains(s.EmployeeId))
            .Select(s => s.EmployeeId)
            .ToListAsync(cancellationToken);

        var missingIds = employeeIds.Except(existingIds).ToList();
        if (missingIds.Count == 0) return;

        var identities = await _employeeIdentityResolver.ResolveAsync(
            missingIds,
            Array.Empty<string>(),
            cancellationToken);

        foreach (var identity in identities)
        {
            _context.EmployeeSnapshots.Add(new PayrollEmployeeSnapshot
            {
                EmployeeId = identity.EmployeeId,
                EmployeeCode = identity.EmployeeCode,
                FullName = identity.FullName
            });
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}
 public class SalaryComputationResult
{
    public decimal GrossSalary { get; set; }
    public decimal TotalDeductions { get; set; }
    public decimal NetPay { get; set; }
    public decimal PFEmployee { get; set; }
    public decimal PFEmployer { get; set; }
    public decimal ESIEmployee { get; set; }
    public decimal ESIEmployer { get; set; }
    public decimal TDS { get; set; }
}
