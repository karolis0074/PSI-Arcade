using Microsoft.EntityFrameworkCore;
using SportMatch.API.Data;
using SportMatch.API.Models;

namespace SportMatch.API.Repositories;

// all async CRUD methods are inherited from Repository<Game>
public class GameRepository : Repository<Game>, IGameRepository
{
    public GameRepository(AppDbContext dbContext) : base(dbContext)
    {
    }

    // filtered in the database, so completed games aren't loaded at all
    public async Task<IReadOnlyList<Game>> GetUnfinishedAsync() =>
        await _dbContext.Games
            .Where(game => game.Status != GameStatus.Completed)
            .ToListAsync();
}
