using Microsoft.Extensions.Hosting;
using Serilog;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;

namespace HRMS.Gateway;

/// <summary>
/// Starts all HRMS microservices automatically when the Gateway starts.
/// Each service runs as a child process — stopping the gateway stops all services.
/// </summary>
public class ServicesLauncher : IHostedService
{
    private readonly List<Process> _processes = new();

    private static readonly (string Name, string Path, int Port)[] Services =
    [
        ("Identity",  @"IdentityService\Identity.API",   5001),
        ("Employee",  @"EmployeeService\Employee.API",   5100),
        ("Workforce", @"WorkforceService\Workforce.API", 5003),
        ("Payroll",   @"PayrollService\Payroll.API",     5088),
        ("Talent",    @"TalentService\Talent.API",       5112),
    ];

    public Task StartAsync(CancellationToken cancellationToken)
    {
        // In Docker each service runs in its own container — skip process launching
        if (Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true")
        {
            Log.Information("Running in Docker — services are managed by docker-compose, skipping ServicesLauncher.");
            return Task.CompletedTask;
        }

        // Kill any stale compiled gateway binary that may be holding port 5053
        KillStaleGatewayBinaries();

        // Resolve the src directory relative to the gateway project
        var gatewayDir = AppContext.BaseDirectory;
        // Walk up from bin/Debug/net10.0 → project root → src
        var srcDir = Path.GetFullPath(Path.Combine(gatewayDir, @"..\..\..\..\.."));

        Log.Information("Starting HRMS services from: {SrcDir}", srcDir);

        foreach (var (name, relativePath, port) in Services)
        {
            // Skip if this service is already listening on its port (e.g. from a previous run)
            if (IsPortInUse(port))
            {
                Log.Information("[{Name}] already running on port {Port} — skipping", name, port);
                continue;
            }

            var projectDir = Path.Combine(srcDir, relativePath);
            if (!Directory.Exists(projectDir))
            {
                Log.Warning("Service directory not found, skipping {Name}: {Dir}", name, projectDir);
                continue;
            }

            var psi = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = "run --no-build -c Release",
                WorkingDirectory = projectDir,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = false,
                RedirectStandardError = false
            };

            var process = new Process { StartInfo = psi };
            process.Start();
            _processes.Add(process);
            Log.Information("[{Name}] started (PID: {Pid})", name, process.Id);
        }

        // Services start in ~2-3s with --no-build; wait 4s to be safe
        Task.Run(async () =>
        {
            await Task.Delay(4000, cancellationToken);
            Log.Information("All services started. Gateway ready at http://localhost:5053/swagger");
        }, cancellationToken);

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        foreach (var process in _processes)
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                    Log.Information("Stopped service PID {Pid}", process.Id);
                }
            }
            catch (Exception ex)
            {
                Log.Warning("Could not stop process {Pid}: {Message}", process.Id, ex.Message);
            }
        }
        return Task.CompletedTask;
    }

    /// <summary>
    /// Returns true if a TCP listener is already bound to the given port on localhost.
    /// </summary>
    private static bool IsPortInUse(int port)
    {
        try
        {
            using var listener = new TcpListener(IPAddress.Loopback, port);
            listener.Start();
            listener.Stop();
            return false; // port was free
        }
        catch (SocketException)
        {
            return true; // port is in use
        }
    }

    /// <summary>
    /// Kills any HRMS.Gateway.exe processes running from the bin folder
    /// (compiled binaries left over from previous runs that hold port 5053).
    /// </summary>
    private static void KillStaleGatewayBinaries()
    {
        try
        {
            var stale = Process.GetProcessesByName("HRMS.Gateway");
            var currentPid = Environment.ProcessId;
            foreach (var p in stale)
            {
                if (p.Id == currentPid) continue; // don't kill ourselves
                try
                {
                    p.Kill(entireProcessTree: true);
                    Log.Warning("Killed stale HRMS.Gateway process (PID: {Pid}) that was holding port 5053", p.Id);
                }
                catch { /* ignore — process may have already exited */ }
            }
        }
        catch { /* ignore */ }
    }
}
