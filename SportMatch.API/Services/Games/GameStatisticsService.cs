using SportMatch.API.DataTransferObjects.Responses;
using SportMatch.API.Models;
using SportMatch.API.Repositories;
using SportMatch.API.Utilities;

namespace SportMatch.API.Services.Games;

public class GameStatisticsService : IGameStatisticsService
{
    private readonly IGameRepository _gameRepository;

    public GameStatisticsService(IGameRepository gameRepository)
    {
        _gameRepository = gameRepository;
    }

    public async Task<GameStatistics> GetOverviewAsync()
    {
        var games = await _gameRepository.GetAllAsync();

        var statistics = new GameStatistics();
        statistics.TotalGames = games.Count;
        statistics.AveragePlayers = GetAveragePlayers(games);
        statistics.MostPopularFieldId = GetMostPopularFieldId(games);
        statistics.MostPopularStartHour = GetMostPopularStartHour(games);
        statistics.UniquePlayers = GetUniquePlayers(games);

        return statistics;
    }

    // hour when most games start, null when there are no games
    private int? GetMostPopularStartHour(IReadOnlyList<Game> games)
    {
        return games
            .GroupBy(game => LocalTime.HourOf(game.StartTime))
            .OrderByDescending(group => group.Count())
            .Select(group => (int?)group.Key)
            .FirstOrDefault();
    }

    private int GetUniquePlayers(IReadOnlyList<Game> games)
    {
        return games
            .SelectMany(game => game.JoinedUsernames)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count();
    }

    // average number of joined players per game
    private double GetAveragePlayers(IReadOnlyList<Game> games)
    {
        // no games yet, so there is nothing to divide by
        if (games.Count == 0)
            return 0;

        return games.Average(game => game.JoinedUsernames.Count);
    }

    // id of the field with the most games, null when there are no games
    private int? GetMostPopularFieldId(IReadOnlyList<Game> games)
    {
        // group the games by field, the largest group is the most popular field
        return games
            .GroupBy(game => game.FootballFieldId)
            .OrderByDescending(group => group.Count())
            .Select(group => (int?)group.Key)
            .FirstOrDefault();
    }
}
