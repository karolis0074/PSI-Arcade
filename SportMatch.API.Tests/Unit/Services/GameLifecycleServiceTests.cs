using NSubstitute;
using SportMatch.API.Common;
using SportMatch.API.Data;
using SportMatch.API.Models;
using SportMatch.API.Options;
using SportMatch.API.Repositories;
using SportMatch.API.Results;
using SportMatch.API.Services.Games;

namespace SportMatch.API.Tests.Unit.Services;

public class GameLifecycleServiceTests
{
    private static readonly DateTime Now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    private static readonly TimeSpan AutoCompleteAfter = TimeSpan.FromHours(3);

    private readonly IGameRepository _gameRepository = Substitute.For<IGameRepository>();
    private readonly IClock _clock = Substitute.For<IClock>();
    private readonly GameLifecycleService _service;

    public GameLifecycleServiceTests()
    {
        _clock.UtcNow.Returns(Now);

        var options = Microsoft.Extensions.Options.Options.Create(
            new GameLifecycleOptions { AutoCompleteAfter = AutoCompleteAfter });
        _service = new GameLifecycleService(_gameRepository, _clock, options);
    }

    private Game MakeGame(DateTime startTime, GameStatus status = GameStatus.Open, int id = 1)
    {
        var game = new Game
        {
            Id = id,
            FootballFieldId = 1,
            CreatedByUsername = "host",
            StartTime = startTime,
            MaxPlayers = 10,
            Status = status
        };
        game.JoinedUsernames.Add("host");
        return game;
    }

    // resolve status

    [Theory]
    [InlineData(GameStatus.Open)]
    [InlineData(GameStatus.AlmostFull)]
    [InlineData(GameStatus.Full)]
    [InlineData(GameStatus.Confirmed)]
    public void ResolveStatus_BeforeStart_KeepsCurrentStatus(GameStatus status)
    {
        // arrange
        var game = MakeGame(Now.AddMinutes(1), status);

        // act
        var result = _service.ResolveStatus(game, Now);

        // assert
        Assert.Equal(status, result);
    }

    [Fact]
    public void ResolveStatus_ExactlyAtStart_ReturnsInProgress()
    {
        // arrange
        var game = MakeGame(Now);

        // act
        var result = _service.ResolveStatus(game, Now);

        // assert
        Assert.Equal(GameStatus.InProgress, result);
    }

    [Fact]
    public void ResolveStatus_JustBeforeAutoComplete_ReturnsInProgress()
    {
        // arrange
        var game = MakeGame(Now - AutoCompleteAfter + TimeSpan.FromSeconds(1), GameStatus.InProgress);

        // act
        var result = _service.ResolveStatus(game, Now);

        // assert
        Assert.Equal(GameStatus.InProgress, result);
    }

    [Fact]
    public void ResolveStatus_ExactlyAtAutoComplete_ReturnsCompleted()
    {
        // arrange
        var game = MakeGame(Now - AutoCompleteAfter, GameStatus.InProgress);

        // act
        var result = _service.ResolveStatus(game, Now);

        // assert
        Assert.Equal(GameStatus.Completed, result);
    }

    [Fact]
    public void ResolveStatus_OpenGameLongAfterStart_ReturnsCompleted()
    {
        // arrange
        var game = MakeGame(Now.AddDays(-1));

        // act
        var result = _service.ResolveStatus(game, Now);

        // assert
        Assert.Equal(GameStatus.Completed, result);
    }

    [Fact]
    public void ResolveStatus_AlreadyCompleted_StaysCompleted()
    {
        // arrange
        var game = MakeGame(Now.AddHours(1), GameStatus.Completed);

        // act
        var result = _service.ResolveStatus(game, Now);

        // assert
        Assert.Equal(GameStatus.Completed, result);
    }

    // advance all

    [Fact]
    public async Task AdvanceAll_UpdatesOnlyChangedGames()
    {
        // arrange
        var upcoming = MakeGame(Now.AddHours(1), GameStatus.Open, id: 1);
        var started = MakeGame(Now.AddMinutes(-5), GameStatus.Full, id: 2);
        var running = MakeGame(Now.AddMinutes(-30), GameStatus.InProgress, id: 3);
        var overdue = MakeGame(Now.AddHours(-4), GameStatus.InProgress, id: 4);
        _gameRepository.GetUnfinishedAsync().Returns(new List<Game> { upcoming, started, running, overdue });

        // act
        var changed = await _service.AdvanceAllAsync();

        // assert
        Assert.Equal(2, changed);
        Assert.Equal(GameStatus.Open, upcoming.Status);
        Assert.Equal(GameStatus.InProgress, started.Status);
        Assert.Equal(GameStatus.InProgress, running.Status);
        Assert.Equal(GameStatus.Completed, overdue.Status);
        await _gameRepository.Received(1).UpdateAsync(started);
        await _gameRepository.Received(1).UpdateAsync(overdue);
        await _gameRepository.DidNotReceive().UpdateAsync(upcoming);
        await _gameRepository.DidNotReceive().UpdateAsync(running);
    }

    [Fact]
    public async Task AdvanceAll_NoUnfinishedGames_ReturnsZero()
    {
        // arrange
        _gameRepository.GetUnfinishedAsync().Returns(new List<Game>());

        // act
        var changed = await _service.AdvanceAllAsync();

        // assert
        Assert.Equal(0, changed);
        await _gameRepository.DidNotReceive().UpdateAsync(Arg.Any<Game>());
    }

    // end

    // makes a game and lets the repository find it by id
    private Game AddGame(DateTime startTime, GameStatus status)
    {
        var game = MakeGame(startTime, status);
        _gameRepository.GetByIdAsync(game.Id).Returns(game);
        return game;
    }

    [Fact]
    public async Task End_GameDoesNotExist_ReturnsGameNotFound()
    {
        // arrange
        _gameRepository.GetByIdAsync(999).Returns((Game?)null);

        // act
        var result = await _service.EndAsync(999, "host");

        // assert
        Assert.Equal(GameLifecycleResult.GameNotFound, result);
    }

    [Fact]
    public async Task End_UserIsNotHost_ReturnsNotHost()
    {
        // arrange
        var game = AddGame(Now.AddMinutes(-10), GameStatus.InProgress);

        // act
        var result = await _service.EndAsync(game.Id, "jonas");

        // assert
        Assert.Equal(GameLifecycleResult.NotHost, result);
        Assert.Equal(GameStatus.InProgress, game.Status);
        await _gameRepository.DidNotReceive().UpdateAsync(Arg.Any<Game>());
    }

    [Fact]
    public async Task End_GameNotStarted_ReturnsNotInProgress()
    {
        // arrange
        var game = AddGame(Now.AddHours(1), GameStatus.Open);

        // act
        var result = await _service.EndAsync(game.Id, "host");

        // assert
        Assert.Equal(GameLifecycleResult.NotInProgress, result);
        Assert.Equal(GameStatus.Open, game.Status);
        await _gameRepository.DidNotReceive().UpdateAsync(Arg.Any<Game>());
    }

    [Fact]
    public async Task End_GameAlreadyCompleted_ReturnsNotInProgress()
    {
        // arrange
        var game = AddGame(Now.AddMinutes(-10), GameStatus.Completed);

        // act
        var result = await _service.EndAsync(game.Id, "host");

        // assert
        Assert.Equal(GameLifecycleResult.NotInProgress, result);
        await _gameRepository.DidNotReceive().UpdateAsync(Arg.Any<Game>());
    }

    [Fact]
    public async Task End_GameInProgress_CompletesAndSaves()
    {
        // arrange
        var game = AddGame(Now.AddMinutes(-10), GameStatus.InProgress);

        // act: usernames are case-insensitive, so this is still the host
        var result = await _service.EndAsync(game.Id, "HOST");

        // assert
        Assert.Equal(GameLifecycleResult.Success, result);
        Assert.Equal(GameStatus.Completed, game.Status);
        await _gameRepository.Received(1).UpdateAsync(game);
    }

    [Fact]
    public async Task End_StartedButStillStoredAsOpen_CompletesAndSaves()
    {
        // arrange: the worker hasn't run since the start time passed
        var game = AddGame(Now.AddSeconds(-20), GameStatus.Open);

        // act
        var result = await _service.EndAsync(game.Id, "host");

        // assert
        Assert.Equal(GameLifecycleResult.Success, result);
        Assert.Equal(GameStatus.Completed, game.Status);
        await _gameRepository.Received(1).UpdateAsync(game);
    }

    // confirm

    [Fact]
    public async Task Confirm_HostBeforeStart_ConfirmsAndSaves()
    {
        // arrange
        var game = AddGame(Now.AddHours(1), GameStatus.Open);

        // act
        var result = await _service.ConfirmAsync(game.Id, "host");

        // assert
        Assert.Equal(GameLifecycleResult.Success, result);
        Assert.Equal(GameStatus.Confirmed, game.Status);
        await _gameRepository.Received(1).UpdateAsync(game);
    }

    [Fact]
    public async Task Confirm_NotHost_ReturnsNotHost()
    {
        // arrange
        var game = AddGame(Now.AddHours(1), GameStatus.Open);

        // act
        var result = await _service.ConfirmAsync(game.Id, "jonas");

        // assert
        Assert.Equal(GameLifecycleResult.NotHost, result);
        await _gameRepository.DidNotReceive().UpdateAsync(Arg.Any<Game>());
    }

    [Theory]
    [InlineData(-1, GameStatus.Open)]
    [InlineData(1, GameStatus.Confirmed)]
    public async Task Confirm_StartedOrAlreadyConfirmed_ReturnsCannotConfirm(int hoursFromNow, GameStatus status)
    {
        // arrange
        var game = AddGame(Now.AddHours(hoursFromNow), status);

        // act
        var result = await _service.ConfirmAsync(game.Id, "host");

        // assert
        Assert.Equal(GameLifecycleResult.CannotConfirm, result);
        await _gameRepository.DidNotReceive().UpdateAsync(Arg.Any<Game>());
    }
}
