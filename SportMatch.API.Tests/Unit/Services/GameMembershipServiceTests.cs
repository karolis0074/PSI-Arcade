using NSubstitute;
using SportMatch.API.Common;
using SportMatch.API.Data;
using SportMatch.API.Models;
using SportMatch.API.Repositories;
using SportMatch.API.Results;
using SportMatch.API.Services.Games;

namespace SportMatch.API.Tests.Unit.Services;

// unit tests: GameMembershipService gets a fake repository and a fake clock made by NSubstitute,
// so no database or real time is used
public class GameMembershipServiceTests
{
    private const int GameId = 1;
    private const int MissingGameId = 999;

    private static readonly DateTime Now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly IGameRepository _gameRepository = Substitute.For<IGameRepository>();
    private readonly IClock _clock = Substitute.For<IClock>();
    private readonly GameMembershipService _service;

    public GameMembershipServiceTests()
    {
        _clock.UtcNow.Returns(Now);
        _gameRepository.GetByIdAsync(MissingGameId).Returns((Game?)null);
        _service = new GameMembershipService(_gameRepository, _clock);
    }

    // makes a game that starts tomorrow and lets the repository find it by id,
    // the host is already joined like in a created game
    private Game AddGame(int maxPlayers, params string[] otherPlayers)
    {
        var game = new Game
        {
            Id = GameId,
            FootballFieldId = 1,
            CreatedByUsername = "host",
            StartTime = Now.AddDays(1),
            MaxPlayers = maxPlayers
        };
        game.JoinedUsernames.Add("host");
        game.JoinedUsernames.AddRange(otherPlayers);
        game.UpdateStatus();

        _gameRepository.GetByIdAsync(GameId).Returns(game);
        return game;
    }

    // ---------- Join ----------

    [Fact]
    public async Task Join_GameDoesNotExist_ReturnsGameNotFound()
    {
        // act
        var result = await _service.JoinAsync(MissingGameId, "jonas");

        // assert
        Assert.Equal(MembershipResult.GameNotFound, result);
    }

    [Fact]
    public async Task Join_GameAlreadyStarted_ReturnsGameStarted()
    {
        // arrange
        var game = AddGame(maxPlayers: 4);
        game.StartTime = Now.AddHours(-1);

        // act
        var result = await _service.JoinAsync(GameId, "jonas");

        // assert
        Assert.Equal(MembershipResult.GameStarted, result);
        Assert.DoesNotContain("jonas", game.JoinedUsernames);
        await _gameRepository.DidNotReceive().UpdateAsync(Arg.Any<Game>());
    }

    [Fact]
    public async Task Join_UserAlreadyJoined_ReturnsAlreadyJoined()
    {
        // arrange
        var game = AddGame(maxPlayers: 4);

        // act
        var result = await _service.JoinAsync(GameId, "host");

        // assert
        Assert.Equal(MembershipResult.AlreadyJoined, result);
        Assert.Single(game.JoinedUsernames);
    }

    [Fact]
    public async Task Join_GameIsFull_ReturnsGameFull()
    {
        // arrange
        var game = AddGame(maxPlayers: 1);    // host takes the only spot

        // act
        var result = await _service.JoinAsync(GameId, "jonas");

        // assert
        Assert.Equal(MembershipResult.GameFull, result);
        Assert.DoesNotContain("jonas", game.JoinedUsernames);
    }

    [Fact]
    public async Task Join_GameIsConfirmed_ReturnsGameConfirmed()
    {
        // arrange
        var game = AddGame(maxPlayers: 4);
        game.Status = GameStatus.Confirmed;

        // act
        var result = await _service.JoinAsync(GameId, "jonas");

        // assert
        Assert.Equal(MembershipResult.GameConfirmed, result);
        Assert.DoesNotContain("jonas", game.JoinedUsernames);
    }

    [Fact]
    public async Task Join_LastFreeSpot_AddsUserSavesAndGameBecomesFull()
    {
        // arrange
        var game = AddGame(maxPlayers: 2);

        // act
        var result = await _service.JoinAsync(GameId, "jonas");

        // assert
        Assert.Equal(MembershipResult.Success, result);
        Assert.Contains("jonas", game.JoinedUsernames);
        Assert.Equal(GameStatus.Full, game.Status);
        await _gameRepository.Received(1).UpdateAsync(game);
    }

    // ---------- Leave ----------

    [Fact]
    public async Task Leave_GameDoesNotExist_ReturnsGameNotFound()
    {
        // act
        var result = await _service.LeaveAsync(MissingGameId, "jonas");

        // assert
        Assert.Equal(MembershipResult.GameNotFound, result);
    }

    [Fact]
    public async Task Leave_GameAlreadyStarted_ReturnsGameStarted()
    {
        // arrange
        var game = AddGame(maxPlayers: 4, "jonas");
        game.StartTime = Now.AddHours(-1);

        // act
        var result = await _service.LeaveAsync(GameId, "jonas");

        // assert
        Assert.Equal(MembershipResult.GameStarted, result);
        Assert.Contains("jonas", game.JoinedUsernames);
    }

    [Fact]
    public async Task Leave_UserNotJoined_ReturnsNotJoined()
    {
        // arrange
        AddGame(maxPlayers: 4);

        // act
        var result = await _service.LeaveAsync(GameId, "jonas");

        // assert
        Assert.Equal(MembershipResult.NotJoined, result);
    }

    [Fact]
    public async Task Leave_UserIsHost_ReturnsHostCannotLeave()
    {
        // arrange
        var game = AddGame(maxPlayers: 4);

        // act
        var result = await _service.LeaveAsync(GameId, "host");

        // assert
        Assert.Equal(MembershipResult.HostCannotLeave, result);
        Assert.Contains("host", game.JoinedUsernames);
    }

    [Fact]
    public async Task Leave_JoinedUser_RemovesUserSavesAndGameIsOpenAgain()
    {
        // arrange
        var game = AddGame(maxPlayers: 2, "jonas");    // the game is full
        Assert.Equal(GameStatus.Full, game.Status);

        // act
        var result = await _service.LeaveAsync(GameId, "jonas");

        // assert
        Assert.Equal(MembershipResult.Success, result);
        Assert.DoesNotContain("jonas", game.JoinedUsernames);
        Assert.Equal(GameStatus.Open, game.Status);
        await _gameRepository.Received(1).UpdateAsync(game);
    }

    // ---------- Kick ----------

    [Fact]
    public async Task Kick_HostKicksPlayer_ReturnsSuccess()
    {
        // arrange
        var game = AddGame(maxPlayers: 4, "jonas");

        // act
        var result = await _service.KickAsync(GameId, "host", "jonas");

        // assert
        Assert.Equal(MembershipResult.Success, result);
        Assert.DoesNotContain("jonas", game.JoinedUsernames);
        await _gameRepository.Received(1).UpdateAsync(game);
    }

    [Fact]
    public async Task Kick_GameDoesNotExist_ReturnsGameNotFound()
    {
        // act
        var result = await _service.KickAsync(MissingGameId, "host", "jonas");

        // assert
        Assert.Equal(MembershipResult.GameNotFound, result);
    }

    [Fact]
    public async Task Kick_NotHost_ReturnsNotHost()
    {
        // arrange
        var game = AddGame(maxPlayers: 4, "jonas", "petras");

        // act
        var result = await _service.KickAsync(GameId, "petras", "jonas");

        // assert
        Assert.Equal(MembershipResult.NotHost, result);
        Assert.Contains("jonas", game.JoinedUsernames);
    }

    [Fact]
    public async Task Kick_GameAlreadyStarted_ReturnsGameStarted()
    {
        // arrange
        var game = AddGame(maxPlayers: 4, "jonas");
        game.StartTime = Now.AddHours(-1);

        // act
        var result = await _service.KickAsync(GameId, "host", "jonas");

        // assert
        Assert.Equal(MembershipResult.GameStarted, result);
        Assert.Contains("jonas", game.JoinedUsernames);
    }

    [Fact]
    public async Task Kick_HostKicksHimself_ReturnsCannotKickHost()
    {
        // arrange
        AddGame(maxPlayers: 4);

        // act
        var result = await _service.KickAsync(GameId, "host", "host");

        // assert
        Assert.Equal(MembershipResult.CannotKickHost, result);
    }

    [Fact]
    public async Task Kick_UserNotInGame_ReturnsNotJoined()
    {
        // arrange
        AddGame(maxPlayers: 4);

        // act
        var result = await _service.KickAsync(GameId, "host", "jonas");

        // assert
        Assert.Equal(MembershipResult.NotJoined, result);
    }

    // ---------- GetSpots ----------

    [Fact]
    public async Task GetSpots_GameExists_ReturnsJoinedMaxAndFree()
    {
        // arrange
        AddGame(maxPlayers: 10);

        // act
        var spots = await _service.GetSpotsAsync(GameId);

        // assert
        Assert.NotNull(spots);
        Assert.Equal(1, spots.Value.Joined);
        Assert.Equal(10, spots.Value.Max);
        Assert.Equal(9, spots.Value.Free);
    }

    [Fact]
    public async Task GetSpots_GameDoesNotExist_ReturnsNull()
    {
        // act
        var spots = await _service.GetSpotsAsync(MissingGameId);

        // assert
        Assert.Null(spots);
    }
}
