using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Payroll.Infrastructure.Persistence;

namespace Payroll.API.Controllers;

[ApiController]
[Route("api/v1/payroll/payslips")]
[Authorize]
public class PayslipController : ControllerBase
{
    private readonly PayrollDbContext _context;
    public PayslipController(PayrollDbContext context) => _context = context;

    /// <summary>Get payslip details for an employee by their payroll detail ID or employee ID</summary>
    [HttpGet("{employeeId}")]
    public async Task<IActionResult> GetPayslip(Guid employeeId)
    {
        var detail = await _context.EmployeePayrollDetails
            .Include(d => d.Run)
            .Where(d => d.EmployeeId == employeeId && !d.IsDeleted)
            .OrderByDescending(d => d.CreatedAt)
            .Select(d => new
            {
                d.Id,
                d.EmployeeId,
                Period = d.Run != null ? d.Run.Period : "N/A",
                d.GrossSalary,
                d.TotalDeductions,
                d.NetPay,
                d.LOPDays,
                Deductions = new
                {
                    d.PFEmployee,
                    d.PFEmployer,
                    d.ESIEmployee,
                    d.ESIEmployer,
                    d.TDS,
                    d.LoanDeduction
                },
                d.ReimbursementTotal,
                d.CreatedAt
            })
            .FirstOrDefaultAsync();

        if (detail is null)
            return NotFound(new { message = $"No payslip found for employee {employeeId}" });

        return Ok(detail);
    }

    /// <summary>Get all payslips for an employee across all payroll runs</summary>
    [HttpGet("{employeeId}/all")]
    public async Task<IActionResult> GetAllPayslips(Guid employeeId)
    {
        var details = await _context.EmployeePayrollDetails
            .Include(d => d.Run)
            .Where(d => d.EmployeeId == employeeId && !d.IsDeleted)
            .OrderByDescending(d => d.CreatedAt)
            .Select(d => new
            {
                d.Id,
                d.EmployeeId,
                Period = d.Run != null ? d.Run.Period : "N/A",
                d.GrossSalary,
                d.TotalDeductions,
                d.NetPay,
                d.LOPDays,
                d.PFEmployee,
                d.ESIEmployee,
                d.TDS,
                d.CreatedAt
            })
            .ToListAsync();

        return Ok(details);
    }
}
