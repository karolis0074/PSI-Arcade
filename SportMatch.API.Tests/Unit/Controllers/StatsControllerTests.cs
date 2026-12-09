using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using SportMatch.API.Controllers;
using SportMatch.API.Monitoring;

namespace SportMatch.API.Tests.Unit.Controllers;

public class StatsControllerTests
{
    [Fact]
    public void GetActiveUsers_ReturnsCountFromTracker()
    {
        // arrange
        var tracker = Substitute.For<IActiveUserTracker>();
        tracker.GetActiveUserCount().Returns(5);
        var controller = new StatsController(tracker);

        // act
        var result = controller.GetActiveUsers();

        // assert
        var ok = Assert.IsType<OkObjectResult>(result);
        var count = ok.Value!.GetType().GetProperty("activeUsers")!.GetValue(ok.Value);
        Assert.Equal(5, count);
    }
}
