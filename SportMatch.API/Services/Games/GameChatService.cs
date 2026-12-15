using SportMatch.API.Common;
using SportMatch.API.Models;
using SportMatch.API.Repositories;
using SportMatch.API.Results;

namespace SportMatch.API.Services.Games;

// a small chat for every game. Only players in JoinedUsernames (the host is one of them) can use it,
// someone who leaves or is kicked loses access straight away
public class GameChatService : IGameChatService
{
    // how many of the newest messages are sent at once
    public const int PageSize = 100;

    private readonly IGameRepository _gameRepository;
    private readonly IGameMessageRepository _messageRepository;
    private readonly IClock _clock;

    public GameChatService(IGameRepository gameRepository, IGameMessageRepository messageRepository, IClock clock)
    {
        _gameRepository = gameRepository;
        _messageRepository = messageRepository;
        _clock = clock;
    }

    public async Task<ChatResult> GetMessagesAsync(int gameId, string username, int afterId)
    {
        var access = await CheckAccessAsync(gameId, username);
        if (access != ChatStatus.Success)
            return new ChatResult(access);

        var messages = await _messageRepository.GetForGameAsync(gameId, Math.Max(afterId, 0), PageSize);
        return new ChatResult(ChatStatus.Success, Messages: messages);
    }

    public async Task<ChatResult> SendAsync(int gameId, string username, string text)
    {
        var trimmed = text?.Trim() ?? string.Empty;
        if (trimmed.Length == 0 || trimmed.Length > GameMessage.MaxTextLength)
            return new ChatResult(ChatStatus.InvalidText);

        var access = await CheckAccessAsync(gameId, username);
        if (access != ChatStatus.Success)
            return new ChatResult(access);

        var message = new GameMessage
        {
            GameId = gameId,
            Username = username,
            Text = trimmed,
            SentAt = _clock.UtcNow
        };
        await _messageRepository.AddAsync(message);
        return new ChatResult(ChatStatus.Success, Message: message);
    }

    private async Task<ChatStatus> CheckAccessAsync(int gameId, string username)
    {
        var game = await _gameRepository.GetByIdAsync(gameId);
        if (game is null)
            return ChatStatus.GameNotFound;

        // usernames are case-insensitive everywhere in the app
        var isPlayer = game.JoinedUsernames.Any(u => u.Equals(username, StringComparison.OrdinalIgnoreCase));
        return isPlayer ? ChatStatus.Success : ChatStatus.NotPlayer;
    }
}
