using SportMatch.API.Models;
using SportMatch.API.Monitoring;
using SportMatch.API.Repositories;

namespace SportMatch.API.Services.Accounts;

public class AuthService : IAuthService
{
    private readonly IAccountRepository _accountRepository;
    private readonly ICryptService _cryptService;
    private readonly IInstrumentationSource _instrumentation;
    private readonly ILogger<AuthService> _logger;

    public AuthService(IAccountRepository accountRepository, ICryptService cryptService,
        IInstrumentationSource instrumentation, ILogger<AuthService> logger)
    {
        _accountRepository = accountRepository;
        _cryptService = cryptService;
        _instrumentation = instrumentation;
        _logger = logger;
    }

    public bool VerifyPassword(Account? account, string password)
    {
        if (account is null || password is null)
            return false;

        return _cryptService.VerifyHash(password, account.PasswordHash);
    }

    public async Task<bool> CheckLoginAsync(string username, string password)
    {
        var account = await _accountRepository.GetByUsernameAsync(username);
        return VerifyPassword(account, password);
    }

    public async Task<string?> LoginAsync(string username, string password)
    {
        var account = await _accountRepository.GetByUsernameAsync(username);
        if (account is null || !VerifyPassword(account, password))
        {
            _instrumentation.LoginFailed();
            _logger.LogWarning("Failed login for {Username}", username);
            return null;
        }

        _logger.LogInformation("User {Username} logged in", username);
        return _cryptService.GenerateToken(account);
    }
}
