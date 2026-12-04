namespace SportMatch.API.Monitoring;

// custom app metrics;
public interface IInstrumentationSource
{
    void GameCreated(int maxPlayers);
    void LoginFailed();
}
