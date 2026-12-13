using SportMatch.API.Results;

namespace SportMatch.API.Services.Games;

public interface IGameChatService
{
    Task<ChatResult> GetMessagesAsync(int gameId, string username, int afterId);
    Task<ChatResult> SendAsync(int gameId, string username, string text);
}
