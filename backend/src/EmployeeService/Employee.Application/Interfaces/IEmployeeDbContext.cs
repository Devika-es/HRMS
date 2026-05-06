using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;
using Employee.Domain.Entities;

namespace Employee.Application.Interfaces;

public interface IEmployeeDbContext
{
    DbSet<EmployeeProfile> Employees { get; }
    DbSet<EmergencyContact> EmergencyContacts { get; }
    DbSet<EmployeeDocument> EmployeeDocuments { get; }
    DbSet<EmploymentHistory> EmploymentHistories { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
