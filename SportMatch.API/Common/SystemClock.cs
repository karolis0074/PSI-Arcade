namespace SportMatch.API.Common;

// real clock used by the app
public class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
