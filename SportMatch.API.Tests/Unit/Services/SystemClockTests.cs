using SportMatch.API.Common;

namespace SportMatch.API.Tests.Unit.Services;

public class SystemClockTests
{
    [Fact]
    public void UtcNow_ReturnsCurrentTimeInUtc()
    {
        // arrange
        var before = DateTime.UtcNow;

        // act
        var now = new SystemClock().UtcNow;

        // assert
        Assert.Equal(DateTimeKind.Utc, now.Kind);
        Assert.InRange(now, before, DateTime.UtcNow);
    }
}
