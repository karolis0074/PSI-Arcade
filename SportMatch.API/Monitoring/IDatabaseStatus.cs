namespace SportMatch.API.Monitoring;

// result of the last database health check, read by the sportmatch.database.up gauge
public interface IDatabaseStatus
{
    // true: reachable, false: unreachable, null: no check has run yet
    bool? IsDatabaseUp { get; }
}
