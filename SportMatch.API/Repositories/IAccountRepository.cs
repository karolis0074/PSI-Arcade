using SportMatch.API.DataTransferObjects.Responses;
using SportMatch.API.Models;
using SportMatch.API.Results;

namespace SportMatch.API.Repositories;

// UpdateAsync, DeleteAsync and the other CRUD methods come from IRepository<Account>
public interface IAccountRepository : IRepository<Account>
{
    Task<Account?> GetByUsernameAsync(string username);
    Task<RegisterResult> TryAddAsync(Account account);

    // usernames that have a profile photo, without loading the photos themselves
    Task<IReadOnlyList<AvatarInfo>> GetAvatarInfosAsync();
}
