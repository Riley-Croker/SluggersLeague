using Microsoft.Extensions.Diagnostics.HealthChecks;
using SluggersLeague.Data;

namespace SluggersLeague.Health;

/// <summary>
/// Reports Healthy only if the app can actually run a query against MariaDB.
/// Used by /health, which deploys (and Docker's healthcheck) can poll.
/// </summary>
public class DatabaseHealthCheck(SluggersDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            var version = await db.GetServerVersionAsync(cancellationToken);
            return HealthCheckResult.Healthy($"Database reachable ({version})");
        }
        catch (Exception ex)
        {
            // The exception message can include server details, so it is logged
            // by the health check middleware but not shown in the response body.
            return HealthCheckResult.Unhealthy("Database unreachable", ex);
        }
    }
}
