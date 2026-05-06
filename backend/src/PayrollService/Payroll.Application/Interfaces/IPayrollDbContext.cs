using Microsoft.EntityFrameworkCore;
using Payroll.Domain.Entities;
using System.Threading;
using System.Threading.Tasks;

namespace Payroll.Application.Interfaces;

public interface IPayrollDbContext
{
    DbSet<SalaryComponent> SalaryComponents { get; }
    DbSet<SalaryStructure> SalaryStructures { get; }
    DbSet<EmployeeSalaryAssignment> EmployeeSalaryAssignments { get; }
    DbSet<PayrollRun> PayrollRuns { get; }
    DbSet<EmployeePayrollDetail> EmployeePayrollDetails { get; }
    DbSet<PayrollLineItem> PayrollLineItems { get; }
    DbSet<LeaveLopRecord> LeaveLopRecords { get; }
    DbSet<PayrollEmployeeSnapshot> EmployeeSnapshots { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
