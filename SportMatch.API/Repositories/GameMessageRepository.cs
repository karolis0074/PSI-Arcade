using Microsoft.EntityFrameworkCore;
using SportMatch.API.Data;
using SportMatch.API.Models;

namespace SportMatch.API.Repositories;

public class GameMessageRepository : Repository<GameMessage>, IGameMessageRepository
{
    public GameMessageRepository(AppDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<IReadOnlyList<GameMessage>> GetForGameAsync(int gameId, int afterId, int limit)
    {
        // Id grows with every new message, so it gives the order and lets the client ask only for new ones
        var newestFirst = await _dbContext.Set<GameMessage>()
            .Where(m => m.GameId == gameId && m.Id > afterId)
            .OrderByDescending(m => m.Id)
            .Take(limit)
            .ToListAsync();

        newestFirst.Reverse();
        return newestFirst;
    }
}
