using Microsoft.EntityFrameworkCore;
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
            // with SQLite CanConnectAsync only checks that the file exists; checking it first
            // keeps the query below from creating a new, empty file when the database is missing
            if (!await _db.Database.CanConnectAsync(cancellationToken))
            {
                _logger.LogError("Health check: cannot connect to the database");
                return HealthCheckResult.Unhealthy("Cannot connect to the database");
            }

            // a real query, so an empty database without tables is not healthy either
            await _db.Accounts.AnyAsync(cancellationToken);
            return HealthCheckResult.Healthy("Database is reachable");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Health check: database query failed");
            return HealthCheckResult.Unhealthy("Cannot connect to the database");
        }
    }
}
