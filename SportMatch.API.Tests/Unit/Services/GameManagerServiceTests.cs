using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using SportMatch.API.Common;
using SportMatch.API.Data;
using SportMatch.API.DataTransferObjects.Requests;
using SportMatch.API.Models;
using SportMatch.API.Monitoring;
using SportMatch.API.Options;
using SportMatch.API.Repositories;
using SportMatch.API.Results;
using SportMatch.API.Services.Games;

namespace SportMatch.API.Tests.Unit.Services;

// Unit tests: GameManagerService gets fake repositories, clock and metrics made by NSubstitute,
// so no database is used and the result never depends on the real time.
public class GameManagerServiceTests
{
    private const int FieldId = 1;
    private const int FieldCapacity = 10;
    private const int GameLengthHours = 3;

    private static readonly DateTime Now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly IGameRepository _gameRepository = Substitute.For<IGameRepository>();
    private readonly ISportFieldRepository _fieldRepository = Substitute.For<ISportFieldRepository>();
    private readonly IClock _clock = Substitute.For<IClock>();
    private readonly IInstrumentationSource _instrumentation = Substitute.For<IInstrumentationSource>();
    private readonly GameManagerService _service;

    // xUnit creates a new instance for every test, so every test starts with clean fakes
    public GameManagerServiceTests()
    {
        _clock.UtcNow.Returns(Now);
        _fieldRepository.GetByIdAsync(FieldId)
            .Returns(new SportField { Id = FieldId, Name = "Test field", Capacity = FieldCapacity });
        // no other games by default, so the field is free
        _gameRepository.GetUnfinishedAsync().Returns(new List<Game>());
        var lifecycleOptions = Microsoft.Extensions.Options.Options.Create(
            new GameLifecycleOptions { AutoCompleteAfter = TimeSpan.FromHours(GameLengthHours) });
        _service = new GameManagerService(_gameRepository, _fieldRepository, _clock,
            _instrumentation,
            NullLogger<GameManagerService>.Instance,
            lifecycleOptions);
    }

    private static CreateGameRequest ValidRequest(int maxPlayers = 4) =>
        new(FieldId, Now.AddDays(1), maxPlayers);

    // makes a game and lets the repository find it by id
    private Game AddGame(string host, int id = 1)
    {
        var game = new Game
        {
            Id = id,
            FootballFieldId = FieldId,
            CreatedByUsername = host,
            StartTime = Now.AddDays(1),
            MaxPlayers = 4
        };
        _gameRepository.GetByIdAsync(id).Returns(game);
        return game;
    }

    // ---------- Create ----------

    [Fact]
    public async Task Create_ValidRequest_SavesGameWithHostJoined()
    {
        var request = ValidRequest(maxPlayers: 4);

        var result = await _service.CreateAsync("host", request);

        Assert.Null(result.Error);
        var saved = result.Game!;
        Assert.Equal("host", saved.CreatedByUsername);
        Assert.Equal(FieldId, saved.FootballFieldId);
        Assert.Equal(request.StartTime, saved.StartTime);
        Assert.Equal(4, saved.MaxPlayers);
        Assert.Equal("host", Assert.Single(saved.JoinedUsernames));
        Assert.Equal(GameStatus.Open, saved.Status);
        await _gameRepository.Received(1).AddAsync(saved);
        _instrumentation.Received(1).GameCreated(4);
    }

    [Fact]
    public async Task Create_StartTimeInPast_ReturnsErrorAndDoesNotSave()
    {
        var request = new CreateGameRequest(FieldId, Now.AddHours(-1), 4);

        var result = await _service.CreateAsync("host", request);

        Assert.Null(result.Game);
        Assert.Equal("StartTime must be in the future", result.Error);
        await _gameRepository.DidNotReceive().AddAsync(Arg.Any<Game>());
        _instrumentation.DidNotReceive().GameCreated(Arg.Any<int>());
    }

    [Fact]
    public async Task Create_StartTimeIsNow_ReturnsErrorAndDoesNotSave()
    {
        var request = new CreateGameRequest(FieldId, Now, 4);

        var result = await _service.CreateAsync("host", request);

        Assert.Null(result.Game);
        Assert.Equal("StartTime must be in the future", result.Error);
        await _gameRepository.DidNotReceive().AddAsync(Arg.Any<Game>());
    }

    [Fact]
    public async Task Create_FieldDoesNotExist_ReturnsErrorAndDoesNotSave()
    {
        _fieldRepository.GetByIdAsync(999).Returns((SportField?)null);
        var request = new CreateGameRequest(999, Now.AddDays(1), 4);

        var result = await _service.CreateAsync("host", request);

        Assert.Null(result.Game);
        Assert.Equal("Sport field not found", result.Error);
        await _gameRepository.DidNotReceive().AddAsync(Arg.Any<Game>());
    }

    [Fact]
    public async Task Create_MaxPlayersOverFieldCapacity_ReturnsErrorAndDoesNotSave()
    {
        var request = ValidRequest(maxPlayers: FieldCapacity + 1);

        var result = await _service.CreateAsync("host", request);

        Assert.Null(result.Game);
        Assert.Equal($"MaxPlayers cannot exceed the field capacity ({FieldCapacity})", result.Error);
        await _gameRepository.DidNotReceive().AddAsync(Arg.Any<Game>());
    }

    [Fact]
    public async Task Create_MaxPlayersEqualsFieldCapacity_SavesGame()
    {
        var request = ValidRequest(maxPlayers: FieldCapacity);

        var result = await _service.CreateAsync("host", request);

        Assert.Null(result.Error);
        Assert.NotNull(result.Game);
        await _gameRepository.Received(1).AddAsync(result.Game!);
    }

    // hours between the existing game's start and the new game's start
    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(-2)]
    public async Task Create_FieldTakenByOverlappingGame_ReturnsErrorAndDoesNotSave(int hoursApart)
    {
        var existing = new Game { Id = 1, FootballFieldId = FieldId, StartTime = Now.AddDays(1) };
        _gameRepository.GetUnfinishedAsync().Returns(new List<Game> { existing });
        var request = new CreateGameRequest(FieldId, existing.StartTime.AddHours(hoursApart), 4);

        var result = await _service.CreateAsync("host", request);

        Assert.Null(result.Game);
        Assert.Equal("The field is already taken at this time", result.Error);
        await _gameRepository.DidNotReceive().AddAsync(Arg.Any<Game>());
    }

    // a game that starts right when the other one would be auto-completed doesn't overlap
    [Theory]
    [InlineData(GameLengthHours)]
    [InlineData(-GameLengthHours)]
    public async Task Create_GameRightBeforeOrAfter_SavesGame(int hoursApart)
    {
        var existing = new Game { Id = 1, FootballFieldId = FieldId, StartTime = Now.AddDays(1) };
        _gameRepository.GetUnfinishedAsync().Returns(new List<Game> { existing });
        var request = new CreateGameRequest(FieldId, existing.StartTime.AddHours(hoursApart), 4);

        var result = await _service.CreateAsync("host", request);

        Assert.Null(result.Error);
        await _gameRepository.Received(1).AddAsync(result.Game!);
    }

    [Fact]
    public async Task Create_SameTimeOnOtherField_SavesGame()
    {
        var existing = new Game { Id = 1, FootballFieldId = FieldId + 1, StartTime = Now.AddDays(1) };
        _gameRepository.GetUnfinishedAsync().Returns(new List<Game> { existing });
        var request = new CreateGameRequest(FieldId, existing.StartTime, 4);

        var result = await _service.CreateAsync("host", request);

        Assert.Null(result.Error);
        await _gameRepository.Received(1).AddAsync(result.Game!);
    }

    // ---------- Delete ----------

    [Fact]
    public async Task Delete_UserIsHost_ReturnsSuccessAndDeletesGame()
    {
        var game = AddGame(host: "host");
        _gameRepository.DeleteAsync(game.Id).Returns(true);

        var result = await _service.DeleteAsync(game.Id, "host");

        Assert.Equal(DeleteGameResult.Success, result);
        await _gameRepository.Received(1).DeleteAsync(game.Id);
    }

    [Fact]
    public async Task Delete_UserIsNotHost_ReturnsNotHostAndKeepsGame()
    {
        var game = AddGame(host: "host");

        var result = await _service.DeleteAsync(game.Id, "jonas");

        Assert.Equal(DeleteGameResult.NotHost, result);
        await _gameRepository.DidNotReceive().DeleteAsync(Arg.Any<int>());
    }

    [Fact]
    public async Task Delete_GameDoesNotExist_ReturnsNotFound()
    {
        const int missingId = 999;
        _gameRepository.GetByIdAsync(missingId).Returns((Game?)null);

        var result = await _service.DeleteAsync(missingId, "host");

        Assert.Equal(DeleteGameResult.NotFound, result);
        await _gameRepository.DidNotReceive().DeleteAsync(Arg.Any<int>());
    }

    [Fact]
    public async Task Delete_RepositoryDeleteFails_ReturnsNotFound()
    {
        // the game exists, but another request deletes it first,
        // so deleting it in the database fails
        var game = AddGame(host: "host");
        _gameRepository.DeleteAsync(game.Id).Returns(false);

        var result = await _service.DeleteAsync(game.Id, "host");

        Assert.Equal(DeleteGameResult.NotFound, result);
    }

    // ---------- GetHostUsername ----------

    [Fact]
    public async Task GetHostUsername_GameExists_ReturnsCreator()
    {
        var game = AddGame(host: "host");

        var host = await _service.GetHostUsernameAsync(game.Id);

        Assert.Equal("host", host);
    }

    [Fact]
    public void GetHostUsername_GameObjectGiven_ReturnsCreator()
    {
        var game = AddGame(host: "host");

        var host = _service.GetHostUsername(game);

        Assert.Equal("host", host);
    }

    [Fact]
    public async Task GetHostUsername_GameDoesNotExist_ReturnsNull()
    {
        const int missingId = 999;
        _gameRepository.GetByIdAsync(missingId).Returns((Game?)null);

        var host = await _service.GetHostUsernameAsync(missingId);

        Assert.Null(host);
    }

    // ---------- IsHost ----------

    [Theory]
    [InlineData("host", true)]
    [InlineData("jonas", false)]
    public async Task IsHost_GameIdGiven_ReturnsTrueOnlyForCreator(string username, bool expected)
    {
        var game = AddGame(host: "host");

        var isHost = await _service.IsHostAsync(username, game.Id);

        Assert.Equal(expected, isHost);
    }

    [Theory]
    [InlineData("host", true)]
    [InlineData("jonas", false)]
    public void IsHost_GameObjectGiven_ReturnsTrueOnlyForCreator(string username, bool expected)
    {
        var game = AddGame(host: "host");

        var isHost = _service.IsHost(username, game);

        Assert.Equal(expected, isHost);
    }

    [Fact]
    public async Task IsHost_UsernameIsNull_ReturnsFalse()
    {
        var game = AddGame(host: "host");

        var isHost = await _service.IsHostAsync(null!, game.Id);

        Assert.False(isHost);
    }

    [Fact]
    public async Task IsHost_GameDoesNotExist_ReturnsFalse()
    {
        const int missingId = 999;
        _gameRepository.GetByIdAsync(missingId).Returns((Game?)null);

        var isHost = await _service.IsHostAsync("host", missingId);

        Assert.False(isHost);
    }
}
