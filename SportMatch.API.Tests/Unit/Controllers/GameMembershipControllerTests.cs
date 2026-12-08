using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using SportMatch.API.Controllers;
using SportMatch.API.DataTransferObjects.Responses;
using SportMatch.API.Models;
using SportMatch.API.Results;
using SportMatch.API.Services.Games;

namespace SportMatch.API.Tests.Unit.Controllers;

// unit tests: GameMembershipController gets a fake service made by NSubstitute, so only the controller is tested
public class GameMembershipControllerTests
{
    private const int GameId = 1;

    private readonly IGameMembershipService _service = Substitute.For<IGameMembershipService>();

    // makes a controller with a logged-in user, so User.Identity.Name works
    private GameMembershipController CreateController(string username)
    {
        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, username) }, "TestAuth");

        return new GameMembershipController(_service)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
            }
        };
    }

    // ---------- Join ----------

    [Fact]
    public async Task Join_ServiceReturnsSuccess_ReturnsOkWithGame()
    {
        // arrange
        _service.JoinAsync(GameId, "jonas").Returns(MembershipResult.Success);
        _service.GetGameAsync(GameId).Returns(new Game { Id = GameId });
        var controller = CreateController("jonas");

        // act
        var result = await controller.Join(GameId);

        // assert
        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(GameId, Assert.IsType<Game>(ok.Value).Id);
    }

    [Fact]
    public async Task Join_LoggedInUser_PassesUsernameAndGameIdToService()
    {
        // arrange
        var controller = CreateController("jonas");

        // act
        await controller.Join(GameId);

        // assert
        await _service.Received(1).JoinAsync(GameId, "jonas");
    }

    [Fact]
    public async Task Join_ServiceReturnsGameNotFound_ReturnsNotFoundWithMessage()
    {
        // arrange
        _service.JoinAsync(GameId, "jonas").Returns(MembershipResult.GameNotFound);
        var controller = CreateController("jonas");

        // act
        var result = await controller.Join(GameId);

        // assert
        var notFound = Assert.IsType<NotFoundObjectResult>(result);
        Assert.Equal("Game not found", notFound.Value);
    }

    [Fact]
    public async Task Join_ServiceReturnsGameFull_ReturnsBadRequestWithMessage()
    {
        // arrange
        _service.JoinAsync(GameId, "jonas").Returns(MembershipResult.GameFull);
        var controller = CreateController("jonas");

        // act
        var result = await controller.Join(GameId);

        // assert
        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("Game is full", badRequest.Value);
    }

    // ---------- Leave ----------

    [Fact]
    public async Task Leave_ServiceReturnsSuccess_ReturnsOkWithGame()
    {
        // arrange
        _service.LeaveAsync(GameId, "jonas").Returns(MembershipResult.Success);
        _service.GetGameAsync(GameId).Returns(new Game { Id = GameId });
        var controller = CreateController("jonas");

        // act
        var result = await controller.Leave(GameId);

        // assert
        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(GameId, Assert.IsType<Game>(ok.Value).Id);
    }

    [Fact]
    public async Task Leave_LoggedInUser_PassesUsernameAndGameIdToService()
    {
        // arrange
        var controller = CreateController("jonas");

        // act
        await controller.Leave(GameId);

        // assert
        await _service.Received(1).LeaveAsync(GameId, "jonas");
    }

    [Fact]
    public async Task Leave_ServiceReturnsGameNotFound_ReturnsNotFoundWithMessage()
    {
        // arrange
        _service.LeaveAsync(GameId, "jonas").Returns(MembershipResult.GameNotFound);
        var controller = CreateController("jonas");

        // act
        var result = await controller.Leave(GameId);

        // assert
        var notFound = Assert.IsType<NotFoundObjectResult>(result);
        Assert.Equal("Game not found", notFound.Value);
    }

    [Fact]
    public async Task Leave_ServiceReturnsHostCannotLeave_ReturnsBadRequestWithMessage()
    {
        // arrange
        _service.LeaveAsync(GameId, "host").Returns(MembershipResult.HostCannotLeave);
        var controller = CreateController("host");

        // act
        var result = await controller.Leave(GameId);

        // assert
        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("Host cannot leave the game", badRequest.Value);
    }

    // ---------- GetSpots ----------

    [Fact]
    public async Task GetSpots_ServiceReturnsSpots_ReturnsOkWithSpots()
    {
        // arrange
        var spots = new GameSpots();
        spots.Joined = 3;
        spots.Max = 10;
        spots.Free = 7;
        _service.GetSpotsAsync(GameId).Returns(spots);
        var controller = CreateController("jonas");

        // act
        var result = await controller.GetSpots(GameId);

        // assert
        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(spots, Assert.IsType<GameSpots>(ok.Value));
    }

    [Fact]
    public async Task GetSpots_ServiceReturnsNull_ReturnsNotFoundWithMessage()
    {
        // arrange
        _service.GetSpotsAsync(GameId).Returns((GameSpots?)null);
        var controller = CreateController("jonas");

        // act
        var result = await controller.GetSpots(GameId);

        // assert
        var notFound = Assert.IsType<NotFoundObjectResult>(result);
        Assert.Equal("Game not found", notFound.Value);
    }
}
