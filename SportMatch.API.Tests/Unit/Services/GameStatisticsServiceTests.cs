using NSubstitute;
using SportMatch.API.Models;
using SportMatch.API.Repositories;
using SportMatch.API.Services.Games;

namespace SportMatch.API.Tests.Unit.Services;

// unit tests: GameStatisticsService gets a fake repository made by NSubstitute, so no database is used
public class GameStatisticsServiceTests
{
    private readonly IRepository<Game> _gameRepository = Substitute.For<IRepository<Game>>();
    private readonly List<Game> _games = new();
    private readonly GameStatisticsService _service;

    public GameStatisticsServiceTests()
    {
        // the repository returns the list, so tests only add games to it
        _gameRepository.GetAllAsync().Returns(_ => (IReadOnlyList<Game>)_games.ToList());
        _service = new GameStatisticsService(_gameRepository);
    }

    // adds a game with this many joined players
    private void AddGame(int fieldId, int players)
    {
        var game = new Game { FootballFieldId = fieldId, MaxPlayers = 10 };

        for (int i = 1; i <= players; i++)
            game.JoinedUsernames.Add("player" + i);

        _games.Add(game);
    }

    [Fact]
    public async Task GetOverview_NoGames_ReturnsZerosAndNoField()
    {
        // act
        var statistics = await _service.GetOverviewAsync();

        // assert
        Assert.Equal(0, statistics.TotalGames);
        Assert.Equal(0, statistics.AveragePlayers);
        Assert.Null(statistics.MostPopularFieldId);
    }

    [Fact]
    public async Task GetOverview_ThreeGames_ReturnsTotalGames()
    {
        // arrange
        AddGame(fieldId: 1, players: 1);
        AddGame(fieldId: 1, players: 1);
        AddGame(fieldId: 2, players: 1);

        // act
        var statistics = await _service.GetOverviewAsync();

        // assert
        Assert.Equal(3, statistics.TotalGames);
    }

    [Fact]
    public async Task GetOverview_GamesWithOneAndTwoPlayers_ReturnsAverageOneAndHalf()
    {
        // arrange
        AddGame(fieldId: 1, players: 1);
        AddGame(fieldId: 1, players: 2);

        // act
        var statistics = await _service.GetOverviewAsync();

        // assert
        Assert.Equal(1.5, statistics.AveragePlayers);
    }

    [Fact]
    public async Task GetOverview_FieldWithMostGames_ReturnsThatField()
    {
        // arrange
        AddGame(fieldId: 1, players: 1);    // field 1 is added first, but has fewer games
        AddGame(fieldId: 2, players: 1);
        AddGame(fieldId: 2, players: 1);

        // act
        var statistics = await _service.GetOverviewAsync();

        // assert
        Assert.Equal(2, statistics.MostPopularFieldId);
    }
}
