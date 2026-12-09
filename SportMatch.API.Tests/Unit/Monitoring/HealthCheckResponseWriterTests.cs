using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using SportMatch.API.Monitoring;

namespace SportMatch.API.Tests.Unit.Monitoring;

public class HealthCheckResponseWriterTests
{
    private static HealthReport Report(params (string name, HealthStatus status, string description)[] checks)
    {
        var entries = checks.ToDictionary(
            c => c.name,
            c => new HealthReportEntry(c.status, c.description, TimeSpan.FromMilliseconds(5), null, null));

        return new HealthReport(entries, TimeSpan.FromMilliseconds(10));
    }

    // runs the writer and returns the JSON it wrote
    private static async Task<(JsonElement Body, HttpContext Context)> WriteAsync(HealthReport report)
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        await HealthCheckResponseWriter.WriteAsync(context, report);

        context.Response.Body.Position = 0;
        var body = await JsonDocument.ParseAsync(context.Response.Body);
        return (body.RootElement.Clone(), context);
    }

    [Fact]
    public async Task Write_SetsJsonContentType()
    {
        var (_, context) = await WriteAsync(Report(("database", HealthStatus.Healthy, "ok")));

        Assert.Equal("application/json", context.Response.ContentType);
    }

    [Fact]
    public async Task Write_HealthyReport_WritesOverallStatusAndCheck()
    {
        var (body, _) = await WriteAsync(Report(("database", HealthStatus.Healthy, "Database is reachable")));

        Assert.Equal("Healthy", body.GetProperty("status").GetString());
        var check = Assert.Single(body.GetProperty("checks").EnumerateArray());
        Assert.Equal("database", check.GetProperty("name").GetString());
        Assert.Equal("Healthy", check.GetProperty("status").GetString());
        Assert.Equal("Database is reachable", check.GetProperty("description").GetString());
        Assert.Equal(5, check.GetProperty("durationMs").GetDouble());
    }

    [Fact]
    public async Task Write_UnhealthyCheck_ShowsWhichCheckFailed()
    {
        var report = Report(
            ("database", HealthStatus.Unhealthy, "Cannot connect to the database"),
            ("disk", HealthStatus.Healthy, "ok"));

        var (body, _) = await WriteAsync(report);

        Assert.Equal("Unhealthy", body.GetProperty("status").GetString());
        var failed = body.GetProperty("checks").EnumerateArray()
            .Single(c => c.GetProperty("status").GetString() == "Unhealthy");
        Assert.Equal("database", failed.GetProperty("name").GetString());
    }

    [Fact]
    public async Task Write_NoChecks_WritesEmptyChecksList()
    {
        var (body, _) = await WriteAsync(Report());

        Assert.Empty(body.GetProperty("checks").EnumerateArray());
        Assert.Equal(10, body.GetProperty("totalDurationMs").GetDouble());
    }
}
