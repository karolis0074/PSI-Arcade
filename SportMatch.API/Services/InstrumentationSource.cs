using System.Diagnostics.Metrics;

namespace SportMatch.API.Services;

// one place for all custom metrics; registered as a singleton
public sealed class InstrumentationSource : IDisposable
{
    public const string MeterName = "SportMatch.API";
    private readonly Meter _meter;

    public InstrumentationSource(ILiveMetricsService liveMetrics)
    {
        string? version = typeof(InstrumentationSource).Assembly.GetName().Version?.ToString();
        _meter = new Meter(MeterName, version);

        // counter: only goes up
        GamesCreated = _meter.CreateCounter<long>("sportmatch.games.created");
        FailedLogins = _meter.CreateCounter<long>("sportmatch.logins.failed");

        // gauge: momentary value, read every time Prometheus scrapes
        _meter.CreateObservableGauge(
            "sportmatch.active_users",
            liveMetrics.GetActiveUserCount,
            description: "Users active in the last 5 minutes");
    }

    public Counter<long> GamesCreated { get; }
    public Counter<long> FailedLogins { get; }

    public void Dispose()
    {
        _meter.Dispose();
    }
}