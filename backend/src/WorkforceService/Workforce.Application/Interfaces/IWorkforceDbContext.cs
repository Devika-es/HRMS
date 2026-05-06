using System.Threading;
using System.Threading.Tasks;
using Workforce.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Workforce.Application.Interfaces;

public interface IWorkforceDbContext
{
    DbSet<Shift> Shifts { get; }
    DbSet<AttendanceRecord> AttendanceRecords { get; }
    DbSet<LeaveRequest> LeaveRequests { get; }
    DbSet<LeaveBalance> LeaveBalances { get; }
    
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
