using SportMatch.API.Data;
using SportMatch.API.Models;
using SportMatch.API.Results;

namespace SportMatch.API.Services.Games;

public interface IGameLifecycleService
{
    GameStatus ResolveStatus(Game game, DateTime now);
    Task<int> AdvanceAllAsync();
    Task<GameLifecycleResult> ConfirmAsync(int gameId, string username);
    Task<GameLifecycleResult> EndAsync(int gameId, string username);
}
