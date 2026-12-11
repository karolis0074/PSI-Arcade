using SportMatch.API.Data;
using SportMatch.API.Models;

namespace SportMatch.API.Services.Games;

public interface IGameLifecycleService
{
    GameStatus ResolveStatus(Game game, DateTime now);
    Task<int> AdvanceAllAsync();
}
