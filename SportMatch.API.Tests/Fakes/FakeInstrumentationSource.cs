using SportMatch.API.Monitoring;

namespace SportMatch.API.Tests.Fakes;

// fake metrics: just counts the calls, so tests can check them without a real Meter
public class FakeInstrumentationSource : IInstrumentationSource
{
    public int GamesCreated { get; private set; }
    public int FailedLogins { get; private set; }
    public List<int> GameSizes { get; } = new();

    public void GameCreated(int maxPlayers)
    {
        GamesCreated++;
        GameSizes.Add(maxPlayers);
    }

    public void LoginFailed() => FailedLogins++;
}
