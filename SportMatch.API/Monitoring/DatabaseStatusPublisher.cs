using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace SportMatch.API.Monitoring;

// receives the background health check reports and keeps the database result for the metric
public class DatabaseStatusPublisher : IHealthCheckPublisher, IDatabaseStatus
{
    private const int Unknown = -1;
    private const int Down = 0;
    private const int Up = 1;

    private volatile int _state = Unknown;

    public bool? IsDatabaseUp => _state switch
    {
        Up => true,
        Down => false,
        _ => null
    };

    public Task PublishAsync(HealthReport report, CancellationToken cancellationToken)
    {
        if (report.Entries.TryGetValue(DatabaseHealthCheck.Name, out var entry))
            _state = entry.Status == HealthStatus.Healthy ? Up : Down;

        return Task.CompletedTask;
    }
}
