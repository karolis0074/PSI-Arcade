namespace SportMatch.API.Options;

// read from the "GameLifecycle" section in appsettings, these defaults are used if it's missing
public class GameLifecycleOptions
{
    // if the host never ends a game, it's completed this long after the start
    public TimeSpan AutoCompleteAfter { get; set; } = TimeSpan.FromHours(3);

    // how often the worker checks game statuses
    public TimeSpan CheckInterval { get; set; } = TimeSpan.FromMinutes(1);
}
