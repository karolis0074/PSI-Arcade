using System.Collections;
using System.Linq.Expressions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SportMatch.API.Data;
using SportMatch.API.Exceptions;
using SportMatch.API.Models;

namespace SportMatch.API.Repositories;

// generic repository: the shared CRUD code is written once and works for every entity type T.
// T must derive from BaseEntity, so only our models (Game, SportField, Account) can be used here.
// every IRepository method talks to the database asynchronously, so no request thread is blocked while waiting.
public class Repository<T> : IRepository<T>, IEnumerable<T> where T : BaseEntity
{
    private readonly AppDbContext _dbContext;

    public Repository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<T> AddAsync(T entity)
    {
        _dbContext.Set<T>().Add(entity);

        try
        {
            await _dbContext.SaveChangesAsync();
        }
        // 2067 is a unique constraint error
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            throw new DuplicateEntityException($"{typeof(T).Name} already exists.", ex);
        }

        return entity;
    }

    // every BaseEntity has an int Id, so the key type is known
    public async Task<T?> GetByIdAsync(int id) =>
        await _dbContext.Set<T>().FindAsync(id);

    public async Task<IReadOnlyList<T>> GetAllAsync() =>
        await _dbContext.Set<T>().ToListAsync();

    // Expression, not Func, so the filter runs in the database
    public async Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate) =>
        await _dbContext.Set<T>().Where(predicate).ToListAsync();

    public async Task<T?> FirstOrDefaultAsync(Expression<Func<T, bool>> predicate) =>
        await _dbContext.Set<T>().FirstOrDefaultAsync(predicate);

    // generic method: TKey is the type of the property we sort by (DateTime, string, int, enum...),
    // the compiler infers it from the lambda, e.g. GetAllOrderedByAsync(g => g.StartTime).
    // TKey must be IComparable, so unsortable things like lists or whole objects don't compile.
    public async Task<IReadOnlyList<T>> GetAllOrderedByAsync<TKey>(Expression<Func<T, TKey>> keySelector)
        where TKey : IComparable =>
        await _dbContext.Set<T>().OrderBy(keySelector).ToListAsync();

    public async Task UpdateAsync(T entity)
    {
        _dbContext.Set<T>().Update(entity);
        await _dbContext.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var entity = await GetByIdAsync(id);
        if (entity is null)
            return false;

        _dbContext.Set<T>().Remove(entity);
        await _dbContext.SaveChangesAsync();
        return true;
    }

    // not in IRepository, so services can't load a whole table synchronously by accident
    public IEnumerator<T> GetEnumerator() =>
        _dbContext.Set<T>().AsEnumerable().GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
