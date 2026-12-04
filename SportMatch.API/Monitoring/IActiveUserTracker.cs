namespace SportMatch.API.Monitoring;

public interface IActiveUserTracker
{
    void UserConnected(string username);
    void UserDisconnected(string username);
    void Heartbeat(string username);
    int GetActiveUserCount();
}