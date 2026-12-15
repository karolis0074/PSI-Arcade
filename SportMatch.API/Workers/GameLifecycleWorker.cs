using Microsoft.Extensions.Options;
using SportMatch.API.Options;
using SportMatch.API.Services.Games;

namespace SportMatch.API.Workers;

// runs in the background for as long as the app runs and keeps game statuses up to date
public class GameLifecycleWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly GameLifecycleOptions _options;
    private readonly ILogger<GameLifecycleWorker> _logger;

    public GameLifecycleWorker(IServiceScopeFactory scopeFactory, IOptions<GameLifecycleOptions> options, ILogger<GameLifecycleWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(_options.CheckInterval);

        try
        {
            do
            {
                await RunOnceAsync();
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) { }
    }

    public async Task RunOnceAsync()
    {
        try
        {
            // the worker is a singleton, but the service and its DbContext are scoped,
            // so every run gets its own scope, the same way every request does
            await using var scope = _scopeFactory.CreateAsyncScope();
            var lifecycle = scope.ServiceProvider.GetRequiredService<IGameLifecycleService>();

            int changed = await lifecycle.AdvanceAllAsync();
            if (changed > 0)
                _logger.LogInformation("Updated the status of {Count} games", changed);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Updating game statuses failed");
        }
    }
}
