using SportMatch.API.DataTransferObjects.Responses;
using SportMatch.API.Results;

namespace SportMatch.API.Services.Accounts;

public record Avatar(byte[] Data, string ContentType, long Version);

public interface IAvatarService
{
    Task<AvatarResult> SetAsync(string username, byte[] data);
    Task<AvatarResult> RemoveAsync(string username);
    Task<Avatar?> GetAsync(string username);
    Task<IReadOnlyList<AvatarInfo>> GetAllInfosAsync();
}
