using Employee.Domain.Entities;
using Employee.Infrastructure.Persistence;
using HRMS.Shared.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Employee.API.Controllers;

[Route("api/v1/admin")]
[ApiController]
[Authorize(Roles = Roles.SystemAdmin)]
public class AdminSyncController : ControllerBase
{
    private static readonly Guid RootManagerId = new("00000000-0000-0000-0000-000000000001");

    private readonly EmployeeDbContext _employeeDb;
    private readonly IConfiguration _configuration;

    public AdminSyncController(EmployeeDbContext employeeDb, IConfiguration configuration)
    {
        _employeeDb = employeeDb;
        _configuration = configuration;
    }

    [HttpPost("sync-users-to-employees")]
    public async Task<ActionResult<UserEmployeeSyncResponse>> SyncUsersToEmployees(CancellationToken cancellationToken)
    {
        var identityConnectionString = GetIdentityConnectionString();
        var identityUsers = await LoadIdentityUsersAsync(identityConnectionString, cancellationToken);
        var details = new List<UserEmployeeSyncDetail>();

        foreach (var user in identityUsers)
        {
            var role = user.Role ?? Roles.Employee;
            var email = user.Email ?? user.UserName ?? string.Empty;

            if (string.Equals(role, Roles.Candidate, StringComparison.OrdinalIgnoreCase))
            {
                details.Add(new UserEmployeeSyncDetail(email, null, "SkippedCandidate"));
                continue;
            }

            if (string.IsNullOrWhiteSpace(email))
            {
                details.Add(new UserEmployeeSyncDetail("(missing email)", null, "Failed: missing email"));
                continue;
            }

            var existing = await _employeeDb.Employees
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(e =>
                    e.UserId == user.Id ||
                    e.Email.ToLower() == email.ToLower(),
                    cancellationToken);

            if (existing is not null)
            {
                if (existing.UserId is null)
                {
                    existing.UserId = user.Id;
                    await _employeeDb.SaveChangesAsync(cancellationToken);
                }

                await TryBackfillIdentityEmployeeIdAsync(identityConnectionString, user.Id, existing.Id, cancellationToken);
                details.Add(new UserEmployeeSyncDetail(email, existing.EmployeeCode, "AlreadyExists"));
                continue;
            }

            await using var tx = await _employeeDb.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                var (department, designation) = MapRole(role);
                var (firstName, lastName) = ParseName(user.FirstName, user.LastName, user.UserName, email);
                var employeeCode = await GenerateEmployeeCodeAsync(cancellationToken);

                var employee = new EmployeeProfile
                {
                    UserId = user.Id,
                    SourceType = EmployeeSourceType.ManualEntry,
                    EmployeeCode = employeeCode,
                    FirstName = firstName,
                    LastName = lastName,
                    Email = email,
                    PersonalEmail = email,
                    Phone = user.PhoneNumber ?? string.Empty,
                    Department = department,
                    Designation = designation,
                    Branch = "Head Office",
                    EmploymentType = "Full-time",
                    Gender = string.Empty,
                    JoiningDate = user.CreatedAt == default ? DateTime.UtcNow.Date : user.CreatedAt.Date,
                    ReportingManagerId = await ResolveSystemAdminManagerAsync(cancellationToken),
                    Status = EmployeeStatus.Active
                };

                _employeeDb.Employees.Add(employee);
                await _employeeDb.SaveChangesAsync(cancellationToken);
                await tx.CommitAsync(cancellationToken);

                await TryBackfillIdentityEmployeeIdAsync(identityConnectionString, user.Id, employee.Id, cancellationToken);
                details.Add(new UserEmployeeSyncDetail(email, employee.EmployeeCode, "Created"));
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync(cancellationToken);
                details.Add(new UserEmployeeSyncDetail(email, null, $"Failed: {ex.Message}"));
            }
        }

        return Ok(new UserEmployeeSyncResponse(
            details.Count(d => d.Status == "Created"),
            details.Count(d => d.Status.StartsWith("Skipped", StringComparison.OrdinalIgnoreCase)),
            details));
    }

    private string GetIdentityConnectionString()
    {
        var configured = _configuration.GetConnectionString("IdentityConnection");
        if (!string.IsNullOrWhiteSpace(configured)) return configured;

        var employeeConnection = _configuration.GetConnectionString("DefaultConnection") ?? string.Empty;
        return employeeConnection.Replace("HRMS_EmployeeDb", "HRMS_IdentityDb", StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<List<IdentityUserRow>> LoadIdentityUsersAsync(string connectionString, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT u.Id, u.Email, u.UserName, u.FirstName, u.LastName, u.PhoneNumber, u.CreatedAt, r.Name AS Role
            FROM Users u
            LEFT JOIN UserRoles ur ON ur.UserId = u.Id
            LEFT JOIN Roles r ON r.Id = ur.RoleId
            WHERE ISNULL(u.IsDeleted, 0) = 0
            ORDER BY u.CreatedAt, u.Email
            """;

        var users = new List<IdentityUserRow>();
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            users.Add(new IdentityUserRow(
                reader.GetGuid(0),
                reader.IsDBNull(1) ? null : reader.GetString(1),
                reader.IsDBNull(2) ? null : reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetString(3),
                reader.IsDBNull(4) ? null : reader.GetString(4),
                reader.IsDBNull(5) ? null : reader.GetString(5),
                reader.IsDBNull(6) ? DateTime.UtcNow : reader.GetDateTime(6),
                reader.IsDBNull(7) ? null : reader.GetString(7)));
        }

        return users;
    }

    private async Task<Guid?> ResolveSystemAdminManagerAsync(CancellationToken cancellationToken)
    {
        var adminId = await _employeeDb.Employees
            .Where(e => !e.IsDeleted && e.Designation == "System Administrator")
            .Select(e => (Guid?)e.Id)
            .FirstOrDefaultAsync(cancellationToken);

        return adminId ?? RootManagerId;
    }

    private async Task<string> GenerateEmployeeCodeAsync(CancellationToken cancellationToken)
    {
        var year = DateTime.UtcNow.Year;
        var countThisYear = await _employeeDb.Employees
            .IgnoreQueryFilters()
            .CountAsync(e => e.CreatedAt.Year == year, cancellationToken);

        return $"EMP-{year}-{(countThisYear + 1):D4}";
    }

    private static (string Department, string Designation) MapRole(string role) => role switch
    {
        Roles.Manager => ("Human Resources", "HR Manager"),
        Roles.PayrollAdmin => ("Finance", "Payroll Administrator"),
        Roles.RecruitmentManager => ("Human Resources", "Recruitment Manager"),
        Roles.Employee => ("General", "Employee"),
        Roles.SystemAdmin => ("IT", "System Administrator"),
        _ => ("General", "Employee")
    };

    private static (string FirstName, string LastName) ParseName(string? firstName, string? lastName, string? userName, string email)
    {
        if (!string.IsNullOrWhiteSpace(firstName))
            return (firstName.Trim(), string.IsNullOrWhiteSpace(lastName) ? "User" : lastName.Trim());

        var seed = !string.IsNullOrWhiteSpace(userName) && !userName.Contains('@')
            ? userName
            : email.Split('@')[0];

        var parts = seed.Replace('.', ' ').Replace('_', ' ').Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch
        {
            0 => ("Employee", "User"),
            1 => (ToTitle(parts[0]), "User"),
            _ => (ToTitle(parts[0]), ToTitle(parts[1]))
        };
    }

    private static string ToTitle(string value) =>
        string.IsNullOrWhiteSpace(value) ? value : char.ToUpperInvariant(value[0]) + value[1..].ToLowerInvariant();

    private static async Task TryBackfillIdentityEmployeeIdAsync(
        string connectionString,
        Guid userId,
        Guid employeeId,
        CancellationToken cancellationToken)
    {
        const string sql = """
            IF COL_LENGTH('Users', 'EmployeeId') IS NOT NULL
            BEGIN
                UPDATE Users SET EmployeeId = @EmployeeId WHERE Id = @UserId
            END
            """;

        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@EmployeeId", employeeId);
        command.Parameters.AddWithValue("@UserId", userId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private sealed record IdentityUserRow(
        Guid Id,
        string? Email,
        string? UserName,
        string? FirstName,
        string? LastName,
        string? PhoneNumber,
        DateTime CreatedAt,
        string? Role);

    /// <summary>
    /// POST /api/v1/admin/recover-hired-candidate
    /// Creates an EmployeeProfile for a hired candidate whose record was never created
    /// (e.g. because Employee Service was down when CandidateHiredEvent was published).
    /// </summary>
    [HttpPost("recover-hired-candidate")]
    public async Task<IActionResult> RecoverHiredCandidate(
        [FromBody] RecoverHiredCandidateRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
            return BadRequest(new { message = "Email is required." });

        var email = request.Email.Trim().ToLower();

        // Check if employee already exists
        var existing = await _employeeDb.Employees
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(e => e.Email.ToLower() == email, cancellationToken);

        if (existing is not null)
            return Conflict(new { message = $"Employee already exists: {existing.EmployeeCode}", employeeCode = existing.EmployeeCode });

        var year = DateTime.UtcNow.Year;
        var countThisYear = await _employeeDb.Employees
            .IgnoreQueryFilters()
            .CountAsync(e => e.CreatedAt.Year == year, cancellationToken);

        var parts = (request.FullName ?? email.Split('@')[0]).Trim().Split(' ', 2);
        var firstName = parts[0];
        var lastName  = parts.Length > 1 ? parts[1] : "User";

        var employee = new EmployeeProfile
        {
            EmployeeCode   = $"EMP-{year}-{(countThisYear + 1):D4}",
            SourceType     = EmployeeSourceType.CandidateHire,
            FirstName      = firstName,
            LastName       = lastName,
            Email          = request.Email.Trim(),
            PersonalEmail  = request.Email.Trim(),
            Phone          = string.Empty,
            Department     = string.IsNullOrWhiteSpace(request.Department) ? "General" : request.Department,
            Designation    = string.IsNullOrWhiteSpace(request.Designation) ? "Employee" : request.Designation,
            Branch         = "Head Office",
            EmploymentType = "Full-time",
            Gender         = string.Empty,
            JoiningDate    = request.JoiningDate?.Date ?? DateTime.UtcNow.Date,
            Status         = EmployeeStatus.Active
        };

        _employeeDb.Employees.Add(employee);
        await _employeeDb.SaveChangesAsync(cancellationToken);

        return Ok(new { message = "Employee profile created successfully.", employeeCode = employee.EmployeeCode, id = employee.Id });
    }
}

public record UserEmployeeSyncResponse(int Synced, int Skipped, IReadOnlyList<UserEmployeeSyncDetail> Details);

public record UserEmployeeSyncDetail(string Email, string? EmployeeCode, string Status);

public record RecoverHiredCandidateRequest(
    string Email,
    string? FullName = null,
    string? Department = null,
    string? Designation = null,
    DateTime? JoiningDate = null);
