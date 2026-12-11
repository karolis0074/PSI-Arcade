using NSubstitute;
using SportMatch.API.Common;
using SportMatch.API.Data;
using SportMatch.API.Models;
using SportMatch.API.Options;
using SportMatch.API.Repositories;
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
}
