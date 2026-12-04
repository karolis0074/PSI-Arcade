using Microsoft.Extensions.Diagnostics.HealthChecks;
using SportMatch.API.Data;

namespace SportMatch.API.Monitoring;

// the API is only healthy if it can reach its database; used by the /health endpoint
public class DatabaseHealthCheck : IHealthCheck
{
    private readonly AppDbContext _db;
    private readonly ILogger<DatabaseHealthCheck> _logger;

    public DatabaseHealthCheck(AppDbContext db, ILogger<DatabaseHealthCheck> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            if (await _db.Database.CanConnectAsync(cancellationToken))
                return HealthCheckResult.Healthy("Database is reachable");

            _logger.LogError("Health check: cannot connect to the database");
            return HealthCheckResult.Unhealthy("Cannot connect to the database");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Health check: database check failed");
            return HealthCheckResult.Unhealthy("Database check failed");
        }
    }
}
