using System.Net;
using System.Text.Json;

namespace SportMatch.API.IntegrationTests;

public class HealthTests
{
    [Fact]
    public async Task Health_DatabaseReachable_ReturnsHealthy()
    {
        await using var factory = new SportMatchFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Healthy", body.RootElement.GetProperty("status").GetString());
        var check = Assert.Single(body.RootElement.GetProperty("checks").EnumerateArray());
        Assert.Equal("database", check.GetProperty("name").GetString());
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
