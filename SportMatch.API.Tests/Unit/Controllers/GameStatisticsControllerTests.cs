using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using SportMatch.API.Controllers;
using SportMatch.API.DataTransferObjects.Responses;
using SportMatch.API.Services.Games;

namespace SportMatch.API.Tests.Unit.Controllers;

// unit tests: GameStatisticsController gets a fake service made by NSubstitute, so only the controller is tested
public class GameStatisticsControllerTests
{
    [Fact]
    public async Task GetStatistics_ServiceReturnsStatistics_ReturnsOkWithSameStatistics()
    {
        // arrange
        var statistics = new GameStatistics { TotalGames = 3, AveragePlayers = 1.5, MostPopularFieldId = 2 };
        var service = Substitute.For<IGameStatisticsService>();
        service.GetOverviewAsync().Returns(statistics);
        var controller = new GameStatisticsController(service);

        // act
        var result = await controller.GetStatistics();

        // assert
        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(statistics, Assert.IsType<GameStatistics>(ok.Value));
    }
}
