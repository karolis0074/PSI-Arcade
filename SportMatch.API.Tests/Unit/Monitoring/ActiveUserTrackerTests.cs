using SportMatch.API.Monitoring;

namespace SportMatch.API.Tests.Unit.Monitoring;

// the 5 minute inactivity timeout is not tested here, because the tracker reads DateTime.UtcNow directly
public class ActiveUserTrackerTests
{
    private readonly ActiveUserTracker _tracker = new();

    [Fact]
    public void GetActiveUserCount_NoUsers_ReturnsZero()
    {
        Assert.Equal(0, _tracker.GetActiveUserCount());
    }

    [Fact]
    public void UserConnected_DifferentUsers_AreCountedSeparately()
    {
        // act
        _tracker.UserConnected("john");
        _tracker.UserConnected("mary");

        // assert
        Assert.Equal(2, _tracker.GetActiveUserCount());
    }

    [Fact]
    public void UserConnected_SameUserWithDifferentCase_IsCountedOnce()
    {
        // act
        _tracker.UserConnected("john");
        _tracker.UserConnected("JOHN");

        // assert
        Assert.Equal(1, _tracker.GetActiveUserCount());
    }

    [Fact]
    public void UserDisconnected_ConnectedUser_IsRemoved()
    {
        // arrange
        _tracker.UserConnected("john");

        // act
        _tracker.UserDisconnected("john");

        // assert
        Assert.Equal(0, _tracker.GetActiveUserCount());
    }

    [Fact]
    public void UserDisconnected_UnknownUser_DoesNothing()
    {
        // arrange
        _tracker.UserConnected("john");

        // act
        _tracker.UserDisconnected("ghost");

        // assert
        Assert.Equal(1, _tracker.GetActiveUserCount());
    }

    [Fact]
    public void Heartbeat_UnknownUser_DoesNotAddThem()
    {
        // act
        _tracker.Heartbeat("ghost");

        // assert
        Assert.Equal(0, _tracker.GetActiveUserCount());
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void Heartbeat_EmptyUsername_IsIgnored(string? username)
    {
        // act
        _tracker.Heartbeat(username!);

        // assert
        Assert.Equal(0, _tracker.GetActiveUserCount());
    }

    [Fact]
    public void Heartbeat_ConnectedUser_StaysCounted()
    {
        // arrange
        _tracker.UserConnected("john");

        // act
        _tracker.Heartbeat("john");

        // assert
        Assert.Equal(1, _tracker.GetActiveUserCount());
    }

    [Fact]
    public void Heartbeat_AfterDisconnect_DoesNotAddUserBack()
    {
        // arrange
        _tracker.UserConnected("john");
        _tracker.UserDisconnected("john");

        // act
        _tracker.Heartbeat("john");

        // assert
        Assert.Equal(0, _tracker.GetActiveUserCount());
    }
}
