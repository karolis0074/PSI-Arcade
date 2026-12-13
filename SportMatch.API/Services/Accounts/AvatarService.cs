using SportMatch.API.Common;
using SportMatch.API.DataTransferObjects.Responses;
using SportMatch.API.Repositories;
using SportMatch.API.Results;

namespace SportMatch.API.Services.Accounts;

// profile photos are stored in the Accounts table. The browser already shrinks them to a small
// square JPEG before uploading, the limit here only protects the server from big files
public class AvatarService : IAvatarService
{
    public const int MaxBytes = 2 * 1024 * 1024;

    private readonly IAccountRepository _accountRepository;
    private readonly IClock _clock;

    public AvatarService(IAccountRepository accountRepository, IClock clock)
    {
        _accountRepository = accountRepository;
        _clock = clock;
    }

    public async Task<AvatarResult> SetAsync(string username, byte[] data)
    {
        if (data.Length == 0)
            return AvatarResult.Empty;
        if (data.Length > MaxBytes)
            return AvatarResult.TooLarge;

        // the type is taken from the file's first bytes, not from what the client says it is
        var contentType = DetectImageType(data);
        if (contentType is null)
            return AvatarResult.NotAnImage;

        var account = await _accountRepository.GetByUsernameAsync(username);
        if (account is null)
            return AvatarResult.NotFound;

        account.AvatarData = data;
        account.AvatarContentType = contentType;
        account.AvatarUpdatedAt = _clock.UtcNow;
        await _accountRepository.UpdateAsync(account);
        return AvatarResult.Success;
    }

    public async Task<AvatarResult> RemoveAsync(string username)
    {
        var account = await _accountRepository.GetByUsernameAsync(username);
        if (account is null)
            return AvatarResult.NotFound;

        account.AvatarData = null;
        account.AvatarContentType = null;
        account.AvatarUpdatedAt = null;
        await _accountRepository.UpdateAsync(account);
        return AvatarResult.Success;
    }

    public async Task<Avatar?> GetAsync(string username)
    {
        var account = await _accountRepository.GetByUsernameAsync(username);
        if (account?.AvatarData is null || account.AvatarContentType is null || account.AvatarUpdatedAt is null)
            return null;

        return new Avatar(account.AvatarData, account.AvatarContentType, AvatarInfo.VersionOf(account.AvatarUpdatedAt.Value));
    }

    public Task<IReadOnlyList<AvatarInfo>> GetAllInfosAsync() => _accountRepository.GetAvatarInfosAsync();

    // JPEG, PNG and WebP files start with fixed bytes ("magic numbers")
    public static string? DetectImageType(byte[] data)
    {
        if (data.Length >= 3 && data[0] == 0xFF && data[1] == 0xD8 && data[2] == 0xFF)
            return "image/jpeg";

        if (data.Length >= 8 && data[0] == 0x89 && data[1] == 0x50 && data[2] == 0x4E && data[3] == 0x47
            && data[4] == 0x0D && data[5] == 0x0A && data[6] == 0x1A && data[7] == 0x0A)
            return "image/png";

        if (data.Length >= 12 && data[0] == 'R' && data[1] == 'I' && data[2] == 'F' && data[3] == 'F'
            && data[8] == 'W' && data[9] == 'E' && data[10] == 'B' && data[11] == 'P')
            return "image/webp";

        return null;
    }
}
