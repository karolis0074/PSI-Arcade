using Microsoft.Extensions.Diagnostics.HealthChecks;
using SportMatch.API.Data;

namespace SportMatch.API.Monitoring;

// can the API reach its database? Used by /health/ready and the sportmatch.database.up metric
public class DatabaseHealthCheck : IHealthCheck
{
    public const string Name = "database";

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
