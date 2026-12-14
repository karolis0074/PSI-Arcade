using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using SportMatch.API.Workers;

namespace SportMatch.API.IntegrationTests;

// starts the real API (Program.cs) in memory with its own empty database and a test JWT key
public class SportMatchFactory : WebApplicationFactory<Program>
{
    // a separate database file for every factory, so tests never share data
    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"sportmatch-test-{Guid.NewGuid()}.db");

    // lets a test remove the database file to simulate a database outage
    public string DatabasePath => _databasePath;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:DefaultConnection", $"Data Source={_databasePath}");
        builder.UseSetting("Jwt:Key", "integration-test-key-that-is-long-enough");
        builder.UseSetting("Jwt:Issuer", "SportMatch.Tests");

        // the worker would change game statuses in the background in the middle of a test,
        // tests that need it call the lifecycle service themselves
        builder.ConfigureTestServices(services =>
        {
            var worker = services.Single(service => service.ImplementationType == typeof(GameLifecycleWorker));
            services.Remove(worker);
        });
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();

        // SQLite keeps closed connections in a pool, so the file has to be released before deleting it
        SqliteConnection.ClearAllPools();
        File.Delete(_databasePath);
    }
}
