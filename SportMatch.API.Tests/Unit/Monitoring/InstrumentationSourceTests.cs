using System.Diagnostics.Metrics;
using NSubstitute;
using SportMatch.API.Monitoring;

namespace SportMatch.API.Tests.Unit.Monitoring;

// unit tests: a MeterListener reads what InstrumentationSource publishes, the same way Prometheus would
public class InstrumentationSourceTests : IDisposable
{
    private readonly IActiveUserTracker _tracker = Substitute.For<IActiveUserTracker>();
    private readonly IDatabaseStatus _databaseStatus = Substitute.For<IDatabaseStatus>();
    private readonly InstrumentationSource _source;
    private readonly MeterListener _listener = new();

    // every value published per instrument name
    private readonly Dictionary<string, List<long>> _measurements = new();

    public InstrumentationSourceTests()
    {
        _tracker.GetActiveUserCount().Returns(3);
        _source = new InstrumentationSource(_tracker, _databaseStatus);

        _listener.InstrumentPublished = (instrument, listener) =>
        {
            if (instrument.Meter.Name == InstrumentationSource.MeterName)
                listener.EnableMeasurementEvents(instrument);
        };
        _listener.SetMeasurementEventCallback<long>((instrument, value, _, _) => Record(instrument.Name, value));
        _listener.SetMeasurementEventCallback<int>((instrument, value, _, _) => Record(instrument.Name, value));
        _listener.Start();
    }

    private void Record(string name, long value)
    {
        if (!_measurements.TryGetValue(name, out var values))
            _measurements[name] = values = new List<long>();
        values.Add(value);
    }

    public void Dispose()
    {
        _listener.Dispose();
        _source.Dispose();
    }

    [Fact]
    public void GameCreated_CountsGameAndRecordsItsSize()
    {
        // act
        _source.GameCreated(8);

        // assert
        Assert.Equal(new long[] { 1 }, _measurements["sportmatch.games.created"]);
        Assert.Equal(new long[] { 8 }, _measurements["sportmatch.games.max_players"]);
    }

    [Fact]
    public void GameCreated_CalledTwice_PublishesEachGameSize()
    {
        // act
        _source.GameCreated(4);
        _source.GameCreated(10);

        // assert
        Assert.Equal(new long[] { 4, 10 }, _measurements["sportmatch.games.max_players"]);
    }

    [Fact]
    public void LoginFailed_CountsOneFailure()
    {
        // act
        _source.LoginFailed();

        // assert
        Assert.Equal(new long[] { 1 }, _measurements["sportmatch.logins.failed"]);
    }

    [Fact]
    public void ActiveUsersGauge_ReadsCountFromTracker()
    {
        // act
        _listener.RecordObservableInstruments();

        // assert
        Assert.Equal(new long[] { 3 }, _measurements["sportmatch.active_users"]);
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public void DatabaseUpGauge_PublishesLastHealthCheckResult(bool isUp, long expected)
    {
        // arrange
        _databaseStatus.IsDatabaseUp.Returns(isUp);

        // act
        _listener.RecordObservableInstruments();

        // assert
        Assert.Equal(new[] { expected }, _measurements["sportmatch.database.up"]);
    }

    [Fact]
    public void DatabaseUpGauge_NoHealthCheckYet_PublishesNothing()
    {
        // arrange
        _databaseStatus.IsDatabaseUp.Returns((bool?)null);

        // act
        _listener.RecordObservableInstruments();

        // assert
        Assert.DoesNotContain("sportmatch.database.up", _measurements.Keys);
    }
}
