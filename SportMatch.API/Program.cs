using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SportMatch.API.Common;
using SportMatch.API.Data;
using SportMatch.API.Exceptions;
using SportMatch.API.Middleware;
using SportMatch.API.Monitoring;
using SportMatch.API.Options;
using SportMatch.API.Repositories;
using SportMatch.API.Services.Accounts;
using SportMatch.API.Services.Games;
using SportMatch.API.Workers;
using System.IdentityModel.Tokens.Jwt;
using System.Text;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using Serilog;
using Serilog.Events;
using Serilog.Sinks.Grafana.Loki;

var builder = WebApplication.CreateBuilder(args);

// Serilog: console + Loki
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)   // keeps "Now listening on..."
    .WriteTo.Console()
    .WriteTo.GrafanaLoki(
        builder.Configuration["Loki:Url"] ?? "http://localhost:3100",
        labels: new[] { new LokiLabel { Key = "app", Value = "sportmatch-api" } })
    .CreateLogger();

builder.Logging.ClearProviders();
builder.Host.UseSerilog();

builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters  // Jwt:Key and Jwt:Issuer have to be set up in user-secrets
    {                                                                  // Look at README-jwt-setup.pdf
        ValidateIssuer = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidateAudience = false,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]
                ?? throw new InvalidOperationException("Jwt:Key is not configured. See README-jwt-setup.pdf")))
    };
});
builder.Services.AddAuthorization();

// connection string comes from appsettings.json instead of being hardcoded
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// repositories (scoped: a new one for every request, together with its own DbContext)
// one generic registration covers IRepository<Game>, IRepository<SportField> and so on
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<ISportFieldRepository, SportFieldRepository>();
builder.Services.AddScoped<IAccountRepository, AccountRepository>();

// services
builder.Services.AddScoped<IGameMembershipService, GameMembershipService>();
builder.Services.AddScoped<IGameManagerService, GameManagerService>();
builder.Services.AddScoped<IGameStatisticsService, GameStatisticsService>();
builder.Services.AddScoped<IGameRecommendationService, GameRecommendationService>();
builder.Services.AddScoped<IGameLifecycleService, GameLifecycleService>();
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddSingleton<ICryptService, CryptService>();
builder.Services.AddSingleton<IClock, SystemClock>();

// game lifecycle: settings from the "GameLifecycle" section, the worker checks statuses in the background
builder.Services.Configure<GameLifecycleOptions>(builder.Configuration.GetSection("GameLifecycle"));
builder.Services.AddHostedService<GameLifecycleWorker>();

// singleton: one shared instance for all requests, so its state must be thread-safe
builder.Services.AddSingleton<IActiveUserTracker, ActiveUserTracker>();

// monitoring: custom metrics + OpenTelemetry exported for Prometheus
builder.Services.AddSingleton<IInstrumentationSource, InstrumentationSource>();

// health: /health answers 200 when the API and its database work, 503 when not
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database");

builder.Services
    .AddOpenTelemetry()
    .WithMetrics(metrics =>
    {
        metrics
            .SetResourceBuilder(ResourceBuilder.CreateDefault().AddService("sportmatch-api"))
            .AddMeter(InstrumentationSource.MeterName)
            .AddRuntimeInstrumentation()
            .AddAspNetCoreInstrumentation()
            .AddPrometheusExporter();
    });

// dependencies of CryptService, injected instead of created with new
builder.Services.AddSingleton<IPasswordHasher<object>, PasswordHasher<object>>();
builder.Services.AddSingleton<JwtSecurityTokenHandler>();

var app = builder.Build();

try
{
    using var scope = app.Services.CreateScope();

    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();

    // SeedIfEmptyAsync() can throw SportFieldDataException
    var sportFields = scope.ServiceProvider.GetRequiredService<ISportFieldRepository>();
    await sportFields.SeedIfEmptyAsync();
}
catch (SportFieldDataException ex)
{
    app.Logger.LogCritical(ex, "Cannot start the API: {Message}", ex.Message);
    return;
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// create it at startup, otherwise the active-users gauge only appears after the first game is created
app.Services.GetRequiredService<IInstrumentationSource>();

// in development the http profile has no https port, so redirecting only logs a warning;
// outside development requests are still redirected to https
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseAuthentication();
app.UseMiddleware<ActivityMiddleware>();   // after authentication, so the user is already known
app.UseAuthorization();

app.MapControllers();
app.MapPrometheusScrapingEndpoint();   // exposes /metrics
app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = HealthCheckResponseWriter.WriteAsync
});

await app.RunAsync();

// lets integration tests start the API with WebApplicationFactory<Program>
public partial class Program { }
