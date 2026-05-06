using MediatR;
using Microsoft.EntityFrameworkCore;
using Payroll.Application.Interfaces;
using Payroll.Domain.Entities;

namespace Payroll.Application.UseCases.PayrollRuns.Queries.GetPayrollRunDetails;

public record PayrollRunSummaryDto(
    Guid RunId,
    string Period,
    string PayGroup,
    string Status,
    decimal TotalGross,
    decimal TotalDeductions,
    decimal TotalNet,
    int EmployeeCount,
    DateTime CreatedAt,
    List<EmployeePayrollDetailDto> Details,
    List<EmployeePayrollDetailDto> Employees
);

public record EmployeePayrollDetailDto(
    Guid EmployeeId,
    string? EmployeeCode,
    string? EmployeeFullName,
    string? EmployeeName,
    decimal GrossSalary,
    decimal TotalDeductions,
    decimal NetPay,
    int LopDays,
    decimal PFEmployee,
    decimal PFEmployer,
    decimal ESIEmployee,
    decimal ESIEmployer,
    decimal TDS,
    string? PayslipUrl
);

public record GetPayrollRunDetailsQuery(Guid RunId) : IRequest<PayrollRunSummaryDto?>;

public class GetPayrollRunDetailsQueryHandler : IRequestHandler<GetPayrollRunDetailsQuery, PayrollRunSummaryDto?>
{
    private readonly IPayrollDbContext _context;
    private readonly ISalaryComputationService _computationService;
    private readonly IEmployeeIdentityResolver _employeeIdentityResolver;

    public GetPayrollRunDetailsQueryHandler(
        IPayrollDbContext context,
        ISalaryComputationService computationService,
        IEmployeeIdentityResolver employeeIdentityResolver)
    {
        _context = context;
        _computationService = computationService;
        _employeeIdentityResolver = employeeIdentityResolver;
    }

    public async Task<PayrollRunSummaryDto?> Handle(GetPayrollRunDetailsQuery request, CancellationToken cancellationToken)
    {
        var run = await _context.PayrollRuns
            .Include(r => r.Details)
            .FirstOrDefaultAsync(r => r.Id == request.RunId, cancellationToken);

        if (run is null) return null;

        var visibleDetailCount = run.Details.Count(d => !d.IsDeleted);
        if (visibleDetailCount == 0 || run.EmployeeCount != visibleDetailCount)
        {
            await RecomputeRunDetails(run, cancellationToken);

            run = await _context.PayrollRuns
                .Include(r => r.Details)
                .FirstOrDefaultAsync(r => r.Id == request.RunId, cancellationToken);

            if (run is null) return null;
        }

        var details = run.Details.Where(d => !d.IsDeleted).ToList();
        await EnsureEmployeeIdentityAsync(details, cancellationToken);

        var totalGross = details.Sum(d => d.GrossSalary);
        var totalDeductions = details.Sum(d => d.TotalDeductions);
        var totalNet = details.Sum(d => d.NetPay);
        var employeeCount = details.Count;
        var detailDtos = details.Select(d =>
        {
            var employeeName = FirstNonEmpty(
                d.EmployeeFullName,
                d.EmployeeCode,
                $"ID:{d.EmployeeId}");

            return new EmployeePayrollDetailDto(
                d.EmployeeId,
                d.EmployeeCode,
                d.EmployeeFullName,
                employeeName,
                d.GrossSalary,
                d.TotalDeductions,
                d.NetPay,
                d.LOPDays,
                d.PFEmployee,
                d.PFEmployer,
                d.ESIEmployee,
                d.ESIEmployer,
                d.TDS,
                d.PayslipUrl
            );
        }).ToList();

        return new PayrollRunSummaryDto(
            run.Id,
            run.Period,
            run.PayGroup,
            run.Status.ToString(),
            totalGross,
            totalDeductions,
            totalNet,
            employeeCount,
            run.CreatedAt,
            detailDtos,
            detailDtos
        );
    }

    private static string FirstNonEmpty(params string?[] values)
        => values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v)) ?? "Unknown";

    private async Task EnsureEmployeeIdentityAsync(
        List<EmployeePayrollDetail> details,
        CancellationToken cancellationToken)
    {
        var missingDetails = details
            .Where(d => string.IsNullOrWhiteSpace(d.EmployeeFullName) || string.IsNullOrWhiteSpace(d.EmployeeCode))
            .ToList();

        if (missingDetails.Count == 0) return;

        var missingIds = missingDetails
            .Select(d => d.EmployeeId)
            .Distinct()
            .ToList();
        var missingCodes = missingDetails
            .Select(d => d.EmployeeCode)
            .Where(code => !string.IsNullOrWhiteSpace(code))
            .Select(code => code!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var snapshotList = await _context.EmployeeSnapshots
            .Where(s => missingIds.Contains(s.EmployeeId) || missingCodes.Contains(s.EmployeeCode))
            .ToListAsync(cancellationToken);

        var snapshotsById = snapshotList
            .GroupBy(s => s.EmployeeId)
            .ToDictionary(g => g.Key, g => g.First());
        var snapshotsByCode = snapshotList
            .Where(s => !string.IsNullOrWhiteSpace(s.EmployeeCode))
            .GroupBy(s => s.EmployeeCode, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var stillMissingIds = missingDetails
            .Where(d => !TryGetSnapshot(d, snapshotsById, snapshotsByCode, out var s)
                || string.IsNullOrWhiteSpace(s.FullName)
                || string.IsNullOrWhiteSpace(s.EmployeeCode))
            .Select(d => d.EmployeeId)
            .Distinct()
            .ToList();

        var stillMissingCodes = missingDetails
            .Where(d => !TryGetSnapshot(d, snapshotsById, snapshotsByCode, out var s)
                || string.IsNullOrWhiteSpace(s.FullName)
                || string.IsNullOrWhiteSpace(s.EmployeeCode))
            .Select(d => d.EmployeeCode)
            .Where(code => !string.IsNullOrWhiteSpace(code))
            .Select(code => code!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (stillMissingIds.Count > 0 || stillMissingCodes.Count > 0)
        {
            var resolved = await _employeeIdentityResolver.ResolveAsync(
                stillMissingIds,
                stillMissingCodes,
                cancellationToken);

            foreach (var identity in resolved)
            {
                if (snapshotsById.TryGetValue(identity.EmployeeId, out var snapshot))
                {
                    snapshot.EmployeeCode = identity.EmployeeCode;
                    snapshot.FullName = identity.FullName;
                    snapshot.UpdatedAt = DateTime.UtcNow;
                }
                else
                {
                    snapshot = new PayrollEmployeeSnapshot
                    {
                        EmployeeId = identity.EmployeeId,
                        EmployeeCode = identity.EmployeeCode,
                        FullName = identity.FullName
                    };
                    _context.EmployeeSnapshots.Add(snapshot);
                }

                snapshotsById[identity.EmployeeId] = snapshot;
                if (!string.IsNullOrWhiteSpace(snapshot.EmployeeCode))
                    snapshotsByCode[snapshot.EmployeeCode] = snapshot;
            }
        }

        var updated = false;
        foreach (var detail in details)
        {
            if (!TryGetSnapshot(detail, snapshotsById, snapshotsByCode, out var snapshot)) continue;

            if (string.IsNullOrWhiteSpace(detail.EmployeeCode) && !string.IsNullOrWhiteSpace(snapshot.EmployeeCode))
            {
                detail.EmployeeCode = snapshot.EmployeeCode;
                updated = true;
            }

            if (string.IsNullOrWhiteSpace(detail.EmployeeFullName) && !string.IsNullOrWhiteSpace(snapshot.FullName))
            {
                detail.EmployeeFullName = snapshot.FullName;
                updated = true;
            }
        }

        if (updated)
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
    }

    private static bool TryGetSnapshot(
        EmployeePayrollDetail detail,
        IReadOnlyDictionary<Guid, PayrollEmployeeSnapshot> snapshotsById,
        IReadOnlyDictionary<string, PayrollEmployeeSnapshot> snapshotsByCode,
        out PayrollEmployeeSnapshot snapshot)
    {
        if (snapshotsById.TryGetValue(detail.EmployeeId, out snapshot!))
            return true;

        if (!string.IsNullOrWhiteSpace(detail.EmployeeCode)
            && snapshotsByCode.TryGetValue(detail.EmployeeCode, out snapshot!))
        {
            return true;
        }

        snapshot = null!;
        return false;
    }

    private async Task RecomputeRunDetails(PayrollRun run, CancellationToken cancellationToken)
    {
        var assignments = await _context.EmployeeSalaryAssignments
            .Include(a => a.Structure)
            .Where(a => !a.IsDeleted && a.EffectiveTo == null && a.Structure != null)
            .ToListAsync(cancellationToken);

        if (!assignments.Any())
        {
            return;
        }

        run.TotalGross = 0;
        run.TotalDeductions = 0;
        run.TotalNet = 0;
        run.EmployeeCount = 0;

        const int workingDays = 22;

        foreach (var assignment in assignments)
        {
            var lopDays = await _context.LeaveLopRecords
                .Where(r => r.EmployeeId == assignment.EmployeeId && r.Period == run.Period)
                .SumAsync(r => r.LopDays, cancellationToken);

            var gross = _computationService.CalculateGross(assignment.CTC, assignment.Structure!, lopDays, workingDays);
            var basic = gross * 0.4m;
            var pfEmployee = _computationService.CalculatePF(basic);
            var esiEmployee = _computationService.CalculateESI(gross);
            var tds = _computationService.CalculateTDS(gross * 12);
            var totalDeductions = pfEmployee + esiEmployee + tds;
            var netPay = gross - totalDeductions;

            var snapshot = await _context.EmployeeSnapshots
                .FirstOrDefaultAsync(s => s.EmployeeId == assignment.EmployeeId, cancellationToken);

            var detail = await _context.EmployeePayrollDetails
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(
                    d => d.RunId == run.Id && d.EmployeeId == assignment.EmployeeId,
                    cancellationToken);

            if (detail is null)
            {
                detail = new EmployeePayrollDetail
                {
                    RunId = run.Id,
                    EmployeeId = assignment.EmployeeId
                };
                _context.EmployeePayrollDetails.Add(detail);
            }

            detail.EmployeeCode = snapshot?.EmployeeCode;
            detail.EmployeeFullName = snapshot?.FullName;
            detail.GrossSalary = gross;
            detail.LOPDays = lopDays;
            detail.PFEmployee = pfEmployee;
            detail.PFEmployer = pfEmployee;
            detail.ESIEmployee = esiEmployee;
            detail.ESIEmployer = Math.Round(gross * 0.0325m, 2);
            detail.TDS = tds;
            detail.TotalDeductions = totalDeductions;
            detail.NetPay = netPay;
            detail.IsDeleted = false;

            run.TotalGross += gross;
            run.TotalDeductions += totalDeductions;
            run.TotalNet += netPay;
            run.EmployeeCount++;
        }

        await _context.SaveChangesAsync(cancellationToken);
    }
}
