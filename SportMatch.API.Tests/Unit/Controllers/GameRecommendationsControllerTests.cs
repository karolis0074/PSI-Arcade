using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using SportMatch.API.Controllers;
using SportMatch.API.DataTransferObjects.Responses;
using SportMatch.API.Models;
using SportMatch.API.Services.Games;

namespace SportMatch.API.Tests.Unit.Controllers;

// Unit tests: GameRecommendationsController gets a fake IGameRecommendationService made by NSubstitute,
// the scoring itself is tested in GameRecommendationServiceTests.
public class GameRecommendationsControllerTests
{
    private readonly IGameRecommendationService _service = Substitute.For<IGameRecommendationService>();

    // makes a controller with a logged-in user, so User.Identity.Name works
    private GameRecommendationsController CreateController(string username)
    {
        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, username) }, "TestAuth");

        return new GameRecommendationsController(_service)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
            }
        };
    }

    [Fact]
    public async Task GetRecommended_WithLocation_ReturnsOkAndPassesUserAndLocation()
    {
        IReadOnlyList<RecommendedGame> recommended = new List<RecommendedGame>
        {
            new(new Game { Id = 1 }, 1.5, 0.8)
        };
        _service.GetRecommendedAsync("jonas", 54.68, 25.28).Returns(recommended);
        var controller = CreateController("jonas");

        var result = await controller.GetRecommended(54.68, 25.28);

        var ok = Assert.IsType<OkObjectResult>(result);
        var games = Assert.IsAssignableFrom<IReadOnlyList<RecommendedGame>>(ok.Value);
        Assert.Equal(1, Assert.Single(games).Game.Id);
        await _service.Received(1).GetRecommendedAsync("jonas", 54.68, 25.28);
    }

    [Fact]
    public async Task GetRecommended_WithoutLocation_ReturnsOkAndPassesNoLocation()
    {
        _service.GetRecommendedAsync(Arg.Any<string>(), Arg.Any<double?>(), Arg.Any<double?>())
            .Returns(new List<RecommendedGame>());
        var controller = CreateController("jonas");

        var result = await controller.GetRecommended(null, null);

        Assert.IsType<OkObjectResult>(result);
        await _service.Received(1).GetRecommendedAsync("jonas", null, null);
    }

    [Theory]
    [InlineData(54.68, null)]
    [InlineData(null, 25.28)]
    public async Task GetRecommended_OnlyOneCoordinate_ReturnsBadRequest(double? lat, double? lng)
    {
        var controller = CreateController("jonas");

        var result = await controller.GetRecommended(lat, lng);

        Assert.IsType<BadRequestObjectResult>(result);
        await _service.DidNotReceive().GetRecommendedAsync(Arg.Any<string>(), Arg.Any<double?>(), Arg.Any<double?>());
    }

    [Theory]
    [InlineData(91.0, 25.28)]
    [InlineData(-91.0, 25.28)]
    [InlineData(54.68, 181.0)]
    [InlineData(54.68, -181.0)]
    public async Task GetRecommended_LocationOutOfRange_ReturnsBadRequest(double lat, double lng)
    {
        var controller = CreateController("jonas");

        var result = await controller.GetRecommended(lat, lng);

        Assert.IsType<BadRequestObjectResult>(result);
        await _service.DidNotReceive().GetRecommendedAsync(Arg.Any<string>(), Arg.Any<double?>(), Arg.Any<double?>());
    }
}
