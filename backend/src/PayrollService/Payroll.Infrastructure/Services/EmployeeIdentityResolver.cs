using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Payroll.Application.Interfaces;

namespace Payroll.Infrastructure.Services;

public sealed class EmployeeIdentityResolver : IEmployeeIdentityResolver
{
    private readonly IConfiguration _configuration;

    public EmployeeIdentityResolver(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task<IReadOnlyCollection<EmployeeIdentity>> ResolveAsync(
        IReadOnlyCollection<Guid> employeeIds,
        IReadOnlyCollection<string> employeeCodes,
        CancellationToken cancellationToken = default)
    {
        var ids = employeeIds.Where(id => id != Guid.Empty).Distinct().ToArray();
        var codes = employeeCodes
            .Where(code => !string.IsNullOrWhiteSpace(code))
            .Select(code => code.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (ids.Length == 0 && codes.Length == 0) return Array.Empty<EmployeeIdentity>();

        var connectionString = GetEmployeeConnectionString();
        if (string.IsNullOrWhiteSpace(connectionString))
            return Array.Empty<EmployeeIdentity>();

        var idParameters = ids
            .Select((id, index) => new SqlParameter($"@id{index}", id))
            .ToArray();
        var codeParameters = codes
            .Select((code, index) => new SqlParameter($"@code{index}", code))
            .ToArray();

        var filters = new List<string>();
        if (idParameters.Length > 0)
            filters.Add($"Id IN ({string.Join(", ", idParameters.Select(p => p.ParameterName))})");
        if (codeParameters.Length > 0)
            filters.Add($"EmployeeCode IN ({string.Join(", ", codeParameters.Select(p => p.ParameterName))})");

        var sql = $"""
            SELECT Id, EmployeeCode, FirstName, LastName
            FROM dbo.Employees
            WHERE IsDeleted = 0
              AND ({string.Join(" OR ", filters)})
            """;

        var result = new Dictionary<Guid, EmployeeIdentity>();

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddRange(idParameters);
        command.Parameters.AddRange(codeParameters);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var employeeId = reader.GetGuid(0);
            var employeeCode = reader.IsDBNull(1) ? string.Empty : reader.GetString(1);
            var firstName = reader.IsDBNull(2) ? string.Empty : reader.GetString(2);
            var lastName = reader.IsDBNull(3) ? string.Empty : reader.GetString(3);
            var fullName = $"{firstName} {lastName}".Trim();

            if (!string.IsNullOrWhiteSpace(fullName) || !string.IsNullOrWhiteSpace(employeeCode))
            {
                result[employeeId] = new EmployeeIdentity(employeeId, employeeCode, fullName);
            }
        }

        return result.Values.ToArray();
    }

    private string GetEmployeeConnectionString()
    {
        var configured = _configuration.GetConnectionString("EmployeeConnection");
        if (!string.IsNullOrWhiteSpace(configured)) return configured;

        var payrollConnection = _configuration.GetConnectionString("DefaultConnection") ?? string.Empty;
        return payrollConnection.Replace("HRMS_PayrollDb", "HRMS_EmployeeDb", StringComparison.OrdinalIgnoreCase);
    }
}
