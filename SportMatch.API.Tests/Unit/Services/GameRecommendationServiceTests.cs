using NSubstitute;
using SportMatch.API.Common;
using SportMatch.API.Data;
using SportMatch.API.Models;
using SportMatch.API.Repositories;
using SportMatch.API.Services.Games;

namespace SportMatch.API.Tests.Unit.Services;

// Unit tests: GameRecommendationService gets fake repositories and a fake clock made by NSubstitute,
// so every game, field and "now" is set up by the test itself.
public class GameRecommendationServiceTests
{
    private const string User = "jonas";

    // the user is in Vilnius center
    private const double UserLatitude = 54.68;
    private const double UserLongitude = 25.28;

    // about 1.1 km and about 92 km from the user
    private const string NearAddress = "54.69, 25.28";
    private const string FarAddress = "54.90, 23.89";

    private static readonly DateTime Now = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private readonly IGameRepository _gameRepository = Substitute.For<IGameRepository>();
    private readonly ISportFieldRepository _fieldRepository = Substitute.For<ISportFieldRepository>();
    private readonly IClock _clock = Substitute.For<IClock>();
    private readonly List<Game> _games = new();
    private readonly List<SportField> _fields = new();
    private readonly GameRecommendationService _service;

    public GameRecommendationServiceTests()
    {
        _clock.UtcNow.Returns(Now);
        // the repositories return the lists, so tests only add games and fields to them
        _gameRepository.GetAllAsync().Returns(_ => (IReadOnlyList<Game>)_games.ToList());
        _fieldRepository.GetAllAsync().Returns(_ => (IReadOnlyList<SportField>)_fields.ToList());
        _service = new GameRecommendationService(_gameRepository, _fieldRepository, _clock);
    }

    private void AddField(int id, string address = NearAddress, string gameType = "Football")
    {
        _fields.Add(new SportField { Id = id, Name = $"Field {id}", Address = address, GameType = gameType, Capacity = 10 });
    }

    // adds a game to the games the fake repository returns, the host is always in the game
    private Game AddGame(int fieldId, double hoursFromNow = 24, int maxPlayers = 10, string[]? players = null)
    {
        var game = new Game
        {
            Id = _games.Count + 1,
            FootballFieldId = fieldId,
            CreatedByUsername = "host",
            StartTime = Now.AddHours(hoursFromNow),
            MaxPlayers = maxPlayers
        };
        game.JoinedUsernames.Add("host");
        game.JoinedUsernames.AddRange(players ?? Array.Empty<string>());

        _games.Add(game);
        return game;
    }

    // ---------- which games are recommended ----------

    [Fact]
    public async Task GetRecommended_NoGames_ReturnsEmptyList()
    {
        var result = await _service.GetRecommendedAsync(User);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetRecommended_GameAlreadyStarted_IsNotRecommended()
    {
        AddField(1);
        AddGame(1, hoursFromNow: -1);

        var result = await _service.GetRecommendedAsync(User);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetRecommended_GameIsFull_IsNotRecommended()
    {
        AddField(1);
        AddGame(1, maxPlayers: 2, players: new[] { "petras" });

        var result = await _service.GetRecommendedAsync(User);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetRecommended_GameIsConfirmed_IsNotRecommended()
    {
        AddField(1);
        AddGame(1).Status = GameStatus.Confirmed;

        var result = await _service.GetRecommendedAsync(User);

        Assert.Empty(result);
    }

    [Theory]
    [InlineData("jonas")]
    [InlineData("Jonas")]
    public async Task GetRecommended_UserAlreadyInGame_IsNotRecommended(string joinedAs)
    {
        AddField(1);
        AddGame(1, players: new[] { joinedAs });

        var result = await _service.GetRecommendedAsync(User);

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetRecommended_UpcomingGameWithFreeSpots_IsRecommended()
    {
        AddField(1);
        var game = AddGame(1);

        var result = await _service.GetRecommendedAsync(User);

        Assert.Equal(game.Id, Assert.Single(result).Game.Id);
    }

    // ---------- distance ----------

    [Fact]
    public async Task GetRecommended_WithLocation_CloserFieldComesFirst()
    {
        AddField(1, FarAddress);
        AddField(2, NearAddress);
        AddGame(1);
        AddGame(2);

        var result = await _service.GetRecommendedAsync(User, UserLatitude, UserLongitude);

        Assert.Equal(new[] { 2, 1 }, result.Select(r => r.Game.FootballFieldId));
    }

    [Fact]
    public async Task GetRecommended_WithLocation_ReturnsDistanceInKilometers()
    {
        AddField(1, NearAddress);
        AddGame(1);

        var result = await _service.GetRecommendedAsync(User, UserLatitude, UserLongitude);

        Assert.Equal(1.11, Assert.Single(result).DistanceKm!.Value, 2);
    }

    [Fact]
    public async Task GetRecommended_WithoutLocation_DistanceIsNull()
    {
        AddField(1);
        AddGame(1);

        var result = await _service.GetRecommendedAsync(User);

        Assert.Null(Assert.Single(result).DistanceKm);
    }

    [Fact]
    public async Task GetRecommended_FieldWithoutCoordinates_DistanceIsNullButGameIsRecommended()
    {
        AddField(1, "Gedimino pr. 9");
        AddGame(1);

        var result = await _service.GetRecommendedAsync(User, UserLatitude, UserLongitude);

        Assert.Null(Assert.Single(result).DistanceKm);
    }

    // ---------- other criteria ----------

    [Fact]
    public async Task GetRecommended_SoonerGameComesFirst()
    {
        AddField(1);
        AddGame(1, hoursFromNow: 48);
        var sooner = AddGame(1, hoursFromNow: 12);

        var result = await _service.GetRecommendedAsync(User);

        Assert.Equal(sooner.Id, result[0].Game.Id);
    }

    [Fact]
    public async Task GetRecommended_GameWithMoreFreeSpotsComesFirst()
    {
        AddField(1);
        AddGame(1, players: new[] { "a", "b", "c", "d", "e", "f" });
        var emptier = AddGame(1);

        var result = await _service.GetRecommendedAsync(User);

        Assert.Equal(emptier.Id, result[0].Game.Id);
    }

    [Fact]
    public async Task GetRecommended_GameOnMorePopularFieldComesFirst()
    {
        AddField(1);
        AddField(2);
        AddGame(1, hoursFromNow: -48);
        AddGame(1, hoursFromNow: -24);
        AddGame(2);
        AddGame(1);

        var result = await _service.GetRecommendedAsync(User);

        Assert.Equal(new[] { 1, 2 }, result.Select(r => r.Game.FootballFieldId));
    }

    [Fact]
    public async Task GetRecommended_SameSportAsUsersEarlierGamesComesFirst()
    {
        AddField(1, gameType: "Football");
        AddField(2, gameType: "Basketball");
        AddField(3, gameType: "Basketball");
        AddGame(3, hoursFromNow: -24, players: new[] { User });
        AddGame(1);
        AddGame(2);

        var result = await _service.GetRecommendedAsync(User);

        Assert.Equal(new[] { 2, 1 }, result.Select(r => r.Game.FootballFieldId));
    }

    [Fact]
    public async Task GetRecommended_GameAtMorePopularHourComesFirst()
    {
        AddField(1);
        AddField(2);
        AddField(3);
        // past games that started one hour later in the day than "now"
        AddGame(3, hoursFromNow: -23);
        AddGame(3, hoursFromNow: -47);
        AddGame(3, hoursFromNow: -71);
        AddGame(1, hoursFromNow: 24);
        AddGame(2, hoursFromNow: 25);

        var result = await _service.GetRecommendedAsync(User);

        Assert.Equal(new[] { 2, 1 }, result.Select(r => r.Game.FootballFieldId));
    }

    [Fact]
    public async Task GetRecommended_Scores_AreBetweenZeroAndOne()
    {
        AddField(1, NearAddress);
        AddField(2, FarAddress, "Basketball");
        AddGame(1, hoursFromNow: 1);
        AddGame(2, hoursFromNow: 500, players: new[] { "a", "b", "c" });

        var result = await _service.GetRecommendedAsync(User, UserLatitude, UserLongitude);

        Assert.All(result, r => Assert.InRange(r.Score, 0, 1));
    }
}