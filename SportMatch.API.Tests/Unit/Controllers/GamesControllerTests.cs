using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using SportMatch.API.Controllers;
using SportMatch.API.Data;
using SportMatch.API.DataTransferObjects.Requests;
using SportMatch.API.Models;
using SportMatch.API.Repositories;
using SportMatch.API.Results;
using SportMatch.API.Services.Games;

namespace SportMatch.API.Tests.Unit.Controllers;

// Unit tests: GamesController gets a fake repository and a fake IGameManagerService made by NSubstitute,
// and every result is checked through the HTTP responses the controller returns.
// The business rules themselves (time, field, capacity) are tested in GameManagerServiceTests.
public class GamesControllerTests
{
    private readonly IRepository<Game> _gameRepository = Substitute.For<IRepository<Game>>();
    private readonly IGameManagerService _service = Substitute.For<IGameManagerService>();
    private readonly IGameLifecycleService _lifecycleService = Substitute.For<IGameLifecycleService>();

    // makes a controller with a logged-in user, so User.Identity.Name works
    private GamesController CreateController(string username)
    {
        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, username) }, "TestAuth");

        return new GamesController(_gameRepository, _service, _lifecycleService)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
            }
        };
    }

    private static CreateGameRequest ValidRequest() => new(1, new DateTime(2026, 1, 2, 12, 0, 0, DateTimeKind.Utc), 4);

    // ---------- GET ----------

    [Fact]
    public async Task GetAll_TwoGamesExist_ReturnsOkWithBothGames()
    {
        IReadOnlyList<Game> games = new List<Game> { new() { Id = 1 }, new() { Id = 2 } };
        _gameRepository.GetAllAsync().Returns(games);
        var controller = CreateController("jonas");

        var result = await controller.GetAll();

        var ok = Assert.IsType<OkObjectResult>(result);
        var returned = Assert.IsAssignableFrom<IReadOnlyList<Game>>(ok.Value);
        Assert.Equal(2, returned.Count);
    }

    [Fact]
    public async Task GetById_GameExists_ReturnsOkWithGame()
    {
        _gameRepository.GetByIdAsync(5).Returns(new Game { Id = 5, CreatedByUsername = "host" });
        var controller = CreateController("jonas");

        var result = await controller.GetById(5);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(5, Assert.IsType<Game>(ok.Value).Id);
    }

    [Fact]
    public async Task GetById_GameDoesNotExist_ReturnsNotFound()
    {
        const int missingId = 999;
        _gameRepository.GetByIdAsync(missingId).Returns((Game?)null);
        var controller = CreateController("jonas");

        var result = await controller.GetById(missingId);

        Assert.IsType<NotFoundResult>(result);
    }

    // ---------- POST ----------

    [Fact]
    public async Task Create_ValidRequest_ReturnsCreatedGameHostedByLoggedInUser()
    {
        var request = ValidRequest();
        var game = new Game { Id = 7, CreatedByUsername = "petras", FootballFieldId = request.FootballFieldId };
        _service.CreateAsync("petras", request).Returns(new CreateGameResult(game, null));
        var controller = CreateController("petras");

        var result = await controller.Create(request);

        var created = Assert.IsType<CreatedAtActionResult>(result);
        Assert.Equal(nameof(GamesController.GetById), created.ActionName);
        Assert.Equal(7, created.RouteValues!["id"]);
        Assert.Same(game, created.Value);
    }

    [Fact]
    public async Task Create_ServiceReturnsError_ReturnsBadRequestWithMessage()
    {
        var request = ValidRequest();
        _service.CreateAsync("petras", request)
            .Returns(new CreateGameResult(null, "MaxPlayers cannot exceed the field capacity (22)"));
        var controller = CreateController("petras");

        var result = await controller.Create(request);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("MaxPlayers cannot exceed the field capacity (22)", badRequest.Value);
    }

    // ---------- DELETE ----------

    [Fact]
    public async Task Delete_ServiceReturnsSuccess_ReturnsNoContent()
    {
        _service.DeleteAsync(1, "petras").Returns(DeleteGameResult.Success);
        var controller = CreateController("petras");

        var result = await controller.Delete(1);

        Assert.IsType<NoContentResult>(result);
    }

    [Fact]
    public async Task Delete_ServiceReturnsNotHost_ReturnsForbid()
    {
        _service.DeleteAsync(1, "jonas").Returns(DeleteGameResult.NotHost);
        var controller = CreateController("jonas");

        var result = await controller.Delete(1);

        Assert.IsType<ForbidResult>(result);
    }

    [Fact]
    public async Task Delete_ServiceReturnsNotFound_ReturnsNotFound()
    {
        _service.DeleteAsync(1, "petras").Returns(DeleteGameResult.NotFound);
        var controller = CreateController("petras");

        var result = await controller.Delete(1);

        Assert.IsType<NotFoundResult>(result);
    }

    // ---------- END ----------

    [Fact]
    public async Task End_ServiceReturnsSuccess_ReturnsOkWithGame()
    {
        _lifecycleService.EndAsync(1, "petras").Returns(GameLifecycleResult.Success);
        _gameRepository.GetByIdAsync(1).Returns(new Game { Id = 1, Status = GameStatus.Completed });
        var controller = CreateController("petras");

        var result = await controller.End(1);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(GameStatus.Completed, Assert.IsType<Game>(ok.Value).Status);
    }

    [Fact]
    public async Task End_ServiceReturnsNotHost_ReturnsForbid()
    {
        _lifecycleService.EndAsync(1, "jonas").Returns(GameLifecycleResult.NotHost);
        var controller = CreateController("jonas");

        var result = await controller.End(1);

        Assert.IsType<ForbidResult>(result);
    }

    [Fact]
    public async Task End_ServiceReturnsGameNotFound_ReturnsNotFoundWithMessage()
    {
        _lifecycleService.EndAsync(1, "petras").Returns(GameLifecycleResult.GameNotFound);
        var controller = CreateController("petras");

        var result = await controller.End(1);

        var notFound = Assert.IsType<NotFoundObjectResult>(result);
        Assert.Equal("Game not found", notFound.Value);
    }

    [Fact]
    public async Task End_ServiceReturnsNotInProgress_ReturnsBadRequestWithMessage()
    {
        _lifecycleService.EndAsync(1, "petras").Returns(GameLifecycleResult.NotInProgress);
        var controller = CreateController("petras");

        var result = await controller.End(1);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result);
        Assert.Equal("Game is not in progress", badRequest.Value);
    }
}
