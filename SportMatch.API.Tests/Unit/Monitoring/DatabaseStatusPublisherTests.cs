using Microsoft.Extensions.Diagnostics.HealthChecks;
using SportMatch.API.Monitoring;

namespace SportMatch.API.Tests.Unit.Monitoring;

public class DatabaseStatusPublisherTests
{
    private readonly DatabaseStatusPublisher _publisher = new();

    private static HealthReport Report(string name, HealthStatus status)
    {
        var entries = new Dictionary<string, HealthReportEntry>
        {
            [name] = new HealthReportEntry(status, null, TimeSpan.FromMilliseconds(5), null, null)
        };
        return new HealthReport(entries, TimeSpan.FromMilliseconds(10));
    }

    [Fact]
    public void IsDatabaseUp_BeforeFirstReport_IsUnknown()
    {
        Assert.False(_publisher.IsDatabaseUp.HasValue);
    }

    [Fact]
    public async Task Publish_DatabaseHealthy_DatabaseIsUp()
    {
        // act
        await _publisher.PublishAsync(Report(DatabaseHealthCheck.Name, HealthStatus.Healthy), CancellationToken.None);

        // assert
        Assert.True(_publisher.IsDatabaseUp);
    }

    [Theory]
    [InlineData(HealthStatus.Unhealthy)]
    [InlineData(HealthStatus.Degraded)]
    public async Task Publish_DatabaseNotHealthy_DatabaseIsDown(HealthStatus status)
    {
        // act
        await _publisher.PublishAsync(Report(DatabaseHealthCheck.Name, status), CancellationToken.None);

        // assert
        Assert.False(_publisher.IsDatabaseUp);
    }

    [Fact]
    public async Task Publish_DatabaseRecovers_DatabaseIsUpAgain()
    {
        // arrange
        await _publisher.PublishAsync(Report(DatabaseHealthCheck.Name, HealthStatus.Unhealthy), CancellationToken.None);

        // act
        await _publisher.PublishAsync(Report(DatabaseHealthCheck.Name, HealthStatus.Healthy), CancellationToken.None);

        // assert
        Assert.True(_publisher.IsDatabaseUp);
    }

    [Fact]
    public async Task Publish_ReportWithoutDatabaseCheck_KeepsLastResult()
    {
        // arrange
        await _publisher.PublishAsync(Report(DatabaseHealthCheck.Name, HealthStatus.Unhealthy), CancellationToken.None);

        // act
        await _publisher.PublishAsync(Report("other", HealthStatus.Healthy), CancellationToken.None);

        // assert
        Assert.False(_publisher.IsDatabaseUp);
    }
}
