using System.Net;
using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace SportMatch.API.IntegrationTests;

public class HealthTests
{
    [Fact]
    public async Task Live_RunsNoChecks_ReturnsHealthy()
    {
        await using var factory = new SportMatchFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Healthy", body.RootElement.GetProperty("status").GetString());
        Assert.Empty(body.RootElement.GetProperty("checks").EnumerateArray());
    }

    [Fact]
    public async Task Ready_DatabaseReachable_ReturnsHealthy()
    {
        await using var factory = new SportMatchFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Healthy", body.RootElement.GetProperty("status").GetString());
        var check = Assert.Single(body.RootElement.GetProperty("checks").EnumerateArray());
        Assert.Equal("database", check.GetProperty("name").GetString());
    }

    [Fact]
    public async Task DatabaseGone_ReadyFailsButApiStaysUp()
    {
        await using var factory = new SportMatchFactory();
        var client = factory.CreateClient();

        // simulate a database outage
        SqliteConnection.ClearAllPools();
        File.Delete(factory.DatabasePath);

        var ready = await client.GetAsync("/health/ready");
        var live = await client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, ready.StatusCode);
        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
    }

    [Fact]
    public async Task DatabaseRecreatedEmpty_ReadyStillFails()
    {
        await using var factory = new SportMatchFactory();
        var client = factory.CreateClient();

        SqliteConnection.ClearAllPools();
        File.Delete(factory.DatabasePath);

        // what SQLite does when a request opens the missing database: a new, empty file without tables
        File.Create(factory.DatabasePath).Dispose();

        var ready = await client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, ready.StatusCode);
    }

    [Fact]
    public async Task Metrics_ReturnsPrometheusText()
    {
        await using var factory = new SportMatchFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/metrics");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("sportmatch_active_users", await response.Content.ReadAsStringAsync());
    }
}
