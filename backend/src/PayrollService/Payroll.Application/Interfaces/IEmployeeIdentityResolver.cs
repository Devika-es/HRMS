namespace Payroll.Application.Interfaces;

public sealed record EmployeeIdentity(Guid EmployeeId, string EmployeeCode, string FullName);

public interface IEmployeeIdentityResolver
{
    Task<IReadOnlyCollection<EmployeeIdentity>> ResolveAsync(
        IReadOnlyCollection<Guid> employeeIds,
        IReadOnlyCollection<string> employeeCodes,
        CancellationToken cancellationToken = default);
}
