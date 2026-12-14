using Microsoft.Extensions.Options;
using SportMatch.API.Common;
using SportMatch.API.Data;
using SportMatch.API.Models;
using SportMatch.API.Options;
using SportMatch.API.Repositories;
using SportMatch.API.Results;

namespace SportMatch.API.Services.Games;

// status changes that depend on time, not on players: started games become InProgress, then Completed
public class GameLifecycleService : IGameLifecycleService
{
    private readonly IGameRepository _gameRepository;
    private readonly IClock _clock;
    private readonly GameLifecycleOptions _options;

    public GameLifecycleService(IGameRepository gameRepository, IClock clock, IOptions<GameLifecycleOptions> options)
    {
        _gameRepository = gameRepository;
        _clock = clock;
        _options = options.Value;
    }

    public GameStatus ResolveStatus(Game game, DateTime now)
    {
        if (game.Status == GameStatus.Completed)
            return GameStatus.Completed;

        // checked before the start time, so a game that was missed (like if the app was off) goes straight to Completed
        if (now >= game.StartTime + _options.AutoCompleteAfter)
            return GameStatus.Completed;

        if (now >= game.StartTime)
            return GameStatus.InProgress;

        // before the start, Open / AlmostFull / Full depend on the player count and Confirmed on the host, so keep it
        return game.Status;
    }

    // returns how many games changed
    public async Task<int> AdvanceAllAsync()
    {
        var now = _clock.UtcNow;
        var games = await _gameRepository.GetUnfinishedAsync();
        int changed = 0;

        foreach (var game in games)
        {
            var status = ResolveStatus(game, now);
            if (status == game.Status)
                continue;

            game.Status = status;
            await _gameRepository.UpdateAsync(game);
            changed++;
        }

        return changed;
    }

    // the host closes the game for new players. If someone leaves or is kicked, UpdateStatus() opens it again
    public async Task<GameLifecycleResult> ConfirmAsync(int gameId, string username)
    {
        var game = await _gameRepository.GetByIdAsync(gameId);

        if (game is null)
            return GameLifecycleResult.GameNotFound;

        if (!game.CreatedByUsername.Equals(username, StringComparison.OrdinalIgnoreCase))
            return GameLifecycleResult.NotHost;

        if (game.Status == GameStatus.Confirmed || game.StartTime <= _clock.UtcNow)
            return GameLifecycleResult.CannotConfirm;

        game.Status = GameStatus.Confirmed;
        await _gameRepository.UpdateAsync(game);

        return GameLifecycleResult.Success;
    }

    public async Task<GameLifecycleResult> EndAsync(int gameId, string username)
    {
        var game = await _gameRepository.GetByIdAsync(gameId);

        if (game is null)
            return GameLifecycleResult.GameNotFound;

        if (!game.CreatedByUsername.Equals(username, StringComparison.OrdinalIgnoreCase))
            return GameLifecycleResult.NotHost;

        // not the stored status: the worker runs once a minute, so a game that just started may still be stored as Open
        if (ResolveStatus(game, _clock.UtcNow) != GameStatus.InProgress)
            return GameLifecycleResult.NotInProgress;

        game.Status = GameStatus.Completed;
        await _gameRepository.UpdateAsync(game);

        return GameLifecycleResult.Success;
    }
}
