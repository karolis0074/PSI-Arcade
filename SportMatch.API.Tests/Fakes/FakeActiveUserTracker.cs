using SportMatch.API.Monitoring;

namespace SportMatch.API.Tests.Fakes;

public class FakeActiveUserTracker : IActiveUserTracker
{
    public void UserConnected(string username) { }

    public void UserDisconnected(string username) { }

    public void Heartbeat(string username) { }

    public int GetActiveUserCount() => 0;
}
