using System.Diagnostics.Metrics;

namespace SportMatch.API.Monitoring;

// one place for all custom metrics; registered as a singleton
public sealed class InstrumentationSource : IInstrumentationSource, IDisposable
{
    public const string MeterName = "SportMatch.API";
    private readonly Meter _meter;
    private readonly Counter<long> _gamesCreated;
    private readonly Counter<long> _failedLogins;
    private readonly Histogram<int> _gameSize;
    private readonly IDatabaseStatus _databaseStatus;

    public InstrumentationSource(IActiveUserTracker activeUserTracker, IDatabaseStatus databaseStatus)
    {
        _databaseStatus = databaseStatus;

        string? version = typeof(InstrumentationSource).Assembly.GetName().Version?.ToString();
        _meter = new Meter(MeterName, version);

        // counter: only goes up
        _gamesCreated = _meter.CreateCounter<long>("sportmatch.games.created");
        _failedLogins = _meter.CreateCounter<long>("sportmatch.logins.failed");

        // start both counters at 0: otherwise a counter only appears in /metrics
        // after its first event, and Grafana shows "No data" until then
        _gamesCreated.Add(0);
        _failedLogins.Add(0);

        // histogram: distribution of values, here how many players new games are made for
        _gameSize = _meter.CreateHistogram<int>(
            "sportmatch.games.max_players",
            unit: "{player}",
            description: "Max players of newly created games");

        // gauge: momentary value, read every time Prometheus scrapes
        _meter.CreateObservableGauge(
            "sportmatch.active_users",
            activeUserTracker.GetActiveUserCount,
            description: "Users active in the last 5 minutes");

        // gauge: result of the last database health check
        _meter.CreateObservableGauge(
            "sportmatch.database.up",
            ObserveDatabaseUp,
            description: "1 when the database is reachable, 0 when not");
    }

    private IEnumerable<Measurement<int>> ObserveDatabaseUp()
    {
        // no health check has run yet
        if (_databaseStatus.IsDatabaseUp is not bool isUp)
            return Array.Empty<Measurement<int>>();

        return new[] { new Measurement<int>(isUp ? 1 : 0) };
    }

    public void GameCreated(int maxPlayers)
    {
        _gamesCreated.Add(1);
        _gameSize.Record(maxPlayers);
    }

    public void LoginFailed() => _failedLogins.Add(1);

    public void Dispose()
    {
        _meter.Dispose();
    }
}