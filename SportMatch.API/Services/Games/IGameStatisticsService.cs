using SportMatch.API.DataTransferObjects.Responses;
namespace SportMatch.API.Services.Games;
public interface IGameStatisticsService
{
    Task<GameStatistics> GetOverviewAsync();
}