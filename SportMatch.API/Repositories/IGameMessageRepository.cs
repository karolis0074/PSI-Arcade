using SportMatch.API.Models;

namespace SportMatch.API.Repositories;

// AddAsync and the other CRUD methods come from IRepository<GameMessage>
public interface IGameMessageRepository : IRepository<GameMessage>
{
    // messages of one game with Id greater than afterId, oldest first, at most `limit` of the newest ones
    Task<IReadOnlyList<GameMessage>> GetForGameAsync(int gameId, int afterId, int limit);
}
