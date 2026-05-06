using Identity.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Identity.Infrastructure.Services;

/// <summary>
/// Background service that purges expired and revoked refresh tokens daily.
/// Keeps the RefreshTokens table lean — max 1 active token per user after login fix.
/// </summary>
public class RefreshTokenCleanupService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<RefreshTokenCleanupService> _logger;
    private static readonly TimeSpan Interval = TimeSpan.FromHours(24);
    private static readonly TimeSpan RevokedRetention = TimeSpan.FromDays(30);

    public RefreshTokenCleanupService(
        IServiceScopeFactory scopeFactory,
        ILogger<RefreshTokenCleanupService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Run once on startup (cleans up the 275-row backlog immediately)
        await PurgeAsync(stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(Interval, stoppingToken);
            await PurgeAsync(stoppingToken);
        }
    }

    private async Task PurgeAsync(CancellationToken ct)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();

            var now = DateTime.UtcNow;
            var revokedCutoff = now.Subtract(RevokedRetention);

            // Delete expired tokens and revoked tokens older than 30 days
            var toDelete = await db.RefreshTokens
                .Where(t => t.Expires < now ||
                            (t.RevokedAt != null && t.RevokedAt < revokedCutoff))
                .ToListAsync(ct);

            if (toDelete.Count > 0)
            {
                db.RefreshTokens.RemoveRange(toDelete);
                await db.SaveChangesAsync(ct);
                _logger.LogInformation("RefreshToken cleanup: purged {Count} expired/revoked tokens.", toDelete.Count);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "RefreshToken cleanup failed.");
        }
    }
}
