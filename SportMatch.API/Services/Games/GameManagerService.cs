using Microsoft.Extensions.Options;
using SportMatch.API.Common;
using SportMatch.API.DataTransferObjects.Requests;
using SportMatch.API.Models;
using SportMatch.API.Monitoring;
using SportMatch.API.Options;
using SportMatch.API.Repositories;
using SportMatch.API.Results;

namespace SportMatch.API.Services.Games;

// creating and deleting games, with all the rules (start time, field exists, field capacity, field is free, host only)
public class GameManagerService : IGameManagerService
{
    private readonly IGameRepository _gameRepository;
    private readonly ISportFieldRepository _sportFieldRepository;
    private readonly IClock _clock;
    private readonly IInstrumentationSource _instrumentation;
    private readonly ILogger<GameManagerService> _logger;
    private readonly GameLifecycleOptions _lifecycleOptions;

    public GameManagerService(IGameRepository gameRepository, ISportFieldRepository sportFieldRepository, IClock clock,
        IInstrumentationSource instrumentation, ILogger<GameManagerService> logger,
        IOptions<GameLifecycleOptions> lifecycleOptions)
    {
        _gameRepository = gameRepository;
        _sportFieldRepository = sportFieldRepository;
        _clock = clock;
        _instrumentation = instrumentation;
        _logger = logger;
        _lifecycleOptions = lifecycleOptions.Value;
    }

    public Task<IReadOnlyList<Game>> GetAllAsync() => _gameRepository.GetAllAsync();

    public Task<Game?> GetByIdAsync(int id) => _gameRepository.GetByIdAsync(id);

    public async Task<CreateGameResult> CreateAsync(string username, CreateGameRequest request)
    {
        if (request.StartTime <= _clock.UtcNow)
            return new CreateGameResult(null, "StartTime must be in the future");

        var field = await _sportFieldRepository.GetByIdAsync(request.FootballFieldId);
        if (field is null)
            return new CreateGameResult(null, "Sport field not found");

        if (request.MaxPlayers > field.Capacity)
            return new CreateGameResult(null, $"MaxPlayers cannot exceed the field capacity ({field.Capacity})");

        if (await IsFieldTakenAsync(request.FootballFieldId, request.StartTime))
            return new CreateGameResult(null, "The field is already taken at this time");

        // host and status come from the server, never from the request body (no over-posting)
        var game = new Game
        {
            FootballFieldId = request.FootballFieldId,
            CreatedByUsername = username,
            StartTime = request.StartTime,
            MaxPlayers = request.MaxPlayers,
            JoinedUsernames = new List<string> { username } // the host plays in their own game
        };
        game.UpdateStatus();

        await _gameRepository.AddAsync(game);
        _instrumentation.GameCreated(game.MaxPlayers);
        _logger.LogInformation("Game {GameId} created by {Username} on field {FieldId}",
            game.Id, username, game.FootballFieldId);
        return new CreateGameResult(game, null);
    }

    public async Task<DeleteGameResult> DeleteAsync(int id, string username)
    {
        var game = await _gameRepository.GetByIdAsync(id);
        if (game is null)
            return DeleteGameResult.NotFound;

        if (!IsHost(username, game))
            return DeleteGameResult.NotHost;

        // the game can be deleted by another request in the meantime
        var deleted = await _gameRepository.DeleteAsync(game.Id);
        return deleted ? DeleteGameResult.Success : DeleteGameResult.NotFound;
    }

    // we don't know how long a game lasts, so we count it as lasting until it's auto-completed.
    // completed games don't hold the field anymore, so ending a game early frees it up
    private async Task<bool> IsFieldTakenAsync(int fieldId, DateTime startTime)
    {
        var gameLength = _lifecycleOptions.AutoCompleteAfter;
        var games = await _gameRepository.GetUnfinishedAsync();

        return games.Any(game => game.FootballFieldId == fieldId
            && game.StartTime < startTime + gameLength
            && startTime < game.StartTime + gameLength);
    }

    public string GetHostUsername(Game game) => game.CreatedByUsername;

    public async Task<string?> GetHostUsernameAsync(int id)
    {
        var game = await _gameRepository.GetByIdAsync(id);
        return game is null ? null : GetHostUsername(game);
    }

    // usernames are case-insensitive everywhere in the app
    public bool IsHost(string username, Game game) =>
        game.CreatedByUsername.Equals(username, StringComparison.OrdinalIgnoreCase);

    public async Task<bool> IsHostAsync(string username, int gameId)
    {
        var game = await _gameRepository.GetByIdAsync(gameId);
        return game is not null && IsHost(username, game);
    }
}
