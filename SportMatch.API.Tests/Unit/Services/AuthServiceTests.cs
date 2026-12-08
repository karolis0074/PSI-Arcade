using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using SportMatch.API.Models;
using SportMatch.API.Monitoring;
using SportMatch.API.Repositories;
using SportMatch.API.Services.Accounts;

namespace SportMatch.API.Tests.Unit.Services;

// unit tests: AuthService gets fake repository and crypt services, so no database or real hashing is used
public class AuthServiceTests
{
    private readonly IAccountRepository _repository = Substitute.For<IAccountRepository>();
    private readonly ICryptService _crypt = Substitute.For<ICryptService>();
    private readonly IInstrumentationSource _instrumentation = Substitute.For<IInstrumentationSource>();
    private readonly AuthService _service;

    public AuthServiceTests()
    {
        _service = new AuthService(_repository, _crypt, _instrumentation, NullLogger<AuthService>.Instance);
    }

    private Account ArrangeAccount(string username, string password, bool passwordMatches = true)
    {
        var account = new Account { Id = 1, Username = username, PasswordHash = "hash" };
        _repository.GetByUsernameAsync(username).Returns(account);
        _crypt.VerifyHash(password, "hash").Returns(passwordMatches);
        _crypt.GenerateToken(account).Returns("token-for-" + username);
        return account;
    }

    [Fact]
    public void VerifyPassword_NullAccount_ReturnsFalse()
    {
        Assert.False(_service.VerifyPassword(null, "secret"));
    }

    [Fact]
    public void VerifyPassword_CorrectPassword_ReturnsTrue()
    {
        // arrange
        var account = ArrangeAccount("john", "secret");

        // act + assert
        Assert.True(_service.VerifyPassword(account, "secret"));
    }

    [Fact]
    public void VerifyPassword_WrongPassword_ReturnsFalse()
    {
        // arrange
        var account = ArrangeAccount("john", "wrong", passwordMatches: false);

        // act + assert
        Assert.False(_service.VerifyPassword(account, "wrong"));
    }

    [Fact]
    public async Task CheckLogin_UnknownUser_ReturnsFalse()
    {
        // arrange
        _repository.GetByUsernameAsync("ghost").Returns((Account?)null);

        // act + assert
        Assert.False(await _service.CheckLoginAsync("ghost", "secret"));
    }

    [Fact]
    public async Task CheckLogin_CorrectPassword_ReturnsTrue()
    {
        // arrange
        ArrangeAccount("john", "secret");

        // act + assert
        Assert.True(await _service.CheckLoginAsync("john", "secret"));
    }

    [Fact]
    public async Task Login_CorrectCredentials_ReturnsTokenAndNoFailureRecorded()
    {
        // arrange
        ArrangeAccount("john", "secret");

        // act
        var token = await _service.LoginAsync("john", "secret");

        // assert
        Assert.Equal("token-for-john", token);
        _instrumentation.DidNotReceive().LoginFailed();
    }

    [Fact]
    public async Task Login_WrongPassword_ReturnsNullAndRecordsFailedLogin()
    {
        // arrange
        ArrangeAccount("john", "wrong", passwordMatches: false);

        // act
        var token = await _service.LoginAsync("john", "wrong");

        // assert
        Assert.Null(token);
        _instrumentation.Received(1).LoginFailed();
        _crypt.DidNotReceive().GenerateToken(Arg.Any<Account>());
    }

    [Fact]
    public async Task Login_UnknownUser_ReturnsNullAndRecordsFailedLogin()
    {
        // arrange
        _repository.GetByUsernameAsync("ghost").Returns((Account?)null);

        // act
        var token = await _service.LoginAsync("ghost", "secret");

        // assert
        Assert.Null(token);
        _instrumentation.Received(1).LoginFailed();
    }
}
