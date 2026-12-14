using System.Linq.Expressions;
using NSubstitute;
using SportMatch.API.Exceptions;
using SportMatch.API.Models;
using SportMatch.API.Repositories;
using SportMatch.API.Results;
using SportMatch.API.Services.Accounts;

namespace SportMatch.API.Tests.Unit.Services;

// unit tests: AccountService gets a fake repository and a fake crypt service, so no database or real hashing is used
public class AccountServiceTests
{
    private readonly IRepository<Account> _repository = Substitute.For<IRepository<Account>>();
    private readonly ICryptService _crypt = Substitute.For<ICryptService>();
    private readonly AccountService _service;

    // the fake repository looks accounts up in this list
    private readonly List<Account> _accounts = new();

    public AccountServiceTests()
    {
        _crypt.Hash(Arg.Any<string>()).Returns(call => "hash:" + call.Arg<string>());
        _repository.FirstOrDefaultAsync(Arg.Any<Expression<Func<Account, bool>>>())
            .Returns(call => _accounts.AsQueryable().FirstOrDefault(call.Arg<Expression<Func<Account, bool>>>()));
        _service = new AccountService(_repository, _crypt);
    }

    [Fact]
    public async Task Register_ValidInput_StoresAccountWithHashedPassword()
    {
        // act
        var result = await _service.RegisterAsync("john_1", "secret");

        // assert
        Assert.Equal(RegisterResult.Success, result);
        await _repository.Received(1).AddAsync(
            Arg.Is<Account>(a => a.Username == "john_1" && a.PasswordHash == "hash:secret"));
    }

    [Fact]
    public async Task Register_UsernameTaken_ReturnsUsernameTakenWithoutSaving()
    {
        // arrange
        _accounts.Add(new Account { Id = 1, Username = "john" });

        // act
        var result = await _service.RegisterAsync("john", "secret");

        // assert
        Assert.Equal(RegisterResult.UsernameTaken, result);
        await _repository.DidNotReceive().AddAsync(Arg.Any<Account>());
        _crypt.DidNotReceive().Hash(Arg.Any<string>());
    }

    [Fact]
    public async Task Register_UsernameAddedBeforeSave_ReturnsUsernameTaken()
    {
        // arrange
        // another request saved the same username first
        _repository.AddAsync(Arg.Any<Account>()).Returns<Account>(_ => throw new DuplicateEntityException("Account already exists."));

        // act
        var result = await _service.RegisterAsync("john", "secret");

        // assert
        Assert.Equal(RegisterResult.UsernameTaken, result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ab")]                        // too short
    [InlineData("twenty_one_characters")]     // 21 characters, one over the limit
    [InlineData("john doe")]                  // space
    [InlineData("john-doe")]                  // dash
    public async Task Register_InvalidUsername_ThrowsAndStoresNothing(string username)
    {
        // act + assert
        await Assert.ThrowsAsync<InvalidAccountException>(() => _service.RegisterAsync(username, "secret"));
        await _repository.DidNotReceive().AddAsync(Arg.Any<Account>());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Register_EmptyPassword_ThrowsAndStoresNothing(string password)
    {
        // act + assert
        await Assert.ThrowsAsync<InvalidAccountException>(() => _service.RegisterAsync("john", password));
        await _repository.DidNotReceive().AddAsync(Arg.Any<Account>());
    }

    [Theory]
    [InlineData("abc")]                  // lower bound
    [InlineData("a1_")]
    [InlineData("twenty_characters_ab")] // upper bound, 20 characters
    public async Task Register_UsernameAtLengthBounds_IsAccepted(string username)
    {
        // act
        var result = await _service.RegisterAsync(username, "secret");

        // assert
        Assert.Equal(RegisterResult.Success, result);
    }

    [Fact]
    public async Task ChangePassword_ExistingAccount_UpdatesHashAndSaves()
    {
        // arrange
        var account = new Account { Id = 1, Username = "john", PasswordHash = "old" };

        // act
        var result = await _service.ChangePasswordAsync(account, "newpass");

        // assert
        Assert.Equal(AccountResult.Success, result);
        Assert.Equal("hash:newpass", account.PasswordHash);
        await _repository.Received(1).UpdateAsync(account);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task ChangePassword_EmptyPassword_ReturnsInvalidInputAndKeepsHash(string newPassword)
    {
        // arrange
        var account = new Account { Id = 1, Username = "john", PasswordHash = "old" };

        // act
        var result = await _service.ChangePasswordAsync(account, newPassword);

        // assert
        Assert.Equal(AccountResult.InvalidInput, result);
        Assert.Equal("old", account.PasswordHash);
        await _repository.DidNotReceive().UpdateAsync(Arg.Any<Account>());
    }

    [Fact]
    public async Task ChangePassword_NullAccount_ReturnsNotFound()
    {
        // act
        var result = await _service.ChangePasswordAsync((Account?)null, "newpass");

        // assert
        Assert.Equal(AccountResult.NotFound, result);
        await _repository.DidNotReceive().UpdateAsync(Arg.Any<Account>());
    }

    [Fact]
    public async Task ChangePasswordByUsername_UnknownUser_ReturnsNotFound()
    {
        // act
        var result = await _service.ChangePasswordAsync("ghost", "newpass");

        // assert
        Assert.Equal(AccountResult.NotFound, result);
    }

    [Fact]
    public async Task ChangePasswordByUsername_KnownUser_UpdatesPassword()
    {
        // arrange
        var account = new Account { Id = 4, Username = "john", PasswordHash = "old" };
        _accounts.Add(account);

        // act
        var result = await _service.ChangePasswordAsync("john", "newpass");

        // assert
        Assert.Equal(AccountResult.Success, result);
        Assert.Equal("hash:newpass", account.PasswordHash);
    }

    [Fact]
    public async Task DeleteAccount_KnownUser_DeletesByIdAndReturnsSuccess()
    {
        // arrange
        _accounts.Add(new Account { Id = 7, Username = "john" });
        _repository.DeleteAsync(7).Returns(true);

        // act
        var result = await _service.DeleteAccountAsync("john");

        // assert
        Assert.Equal(AccountResult.Success, result);
        await _repository.Received(1).DeleteAsync(7);
    }

    [Fact]
    public async Task DeleteAccount_UnknownUser_ReturnsNotFoundWithoutDeleting()
    {
        // act
        var result = await _service.DeleteAccountAsync("ghost");

        // assert
        Assert.Equal(AccountResult.NotFound, result);
        await _repository.DidNotReceive().DeleteAsync(Arg.Any<int>());
    }

    [Fact]
    public async Task DeleteAccount_RepositoryFailsToDelete_ReturnsNotFound()
    {
        // arrange
        _accounts.Add(new Account { Id = 7, Username = "john" });
        _repository.DeleteAsync(7).Returns(false);

        // act
        var result = await _service.DeleteAccountAsync("john");

        // assert
        Assert.Equal(AccountResult.NotFound, result);
    }
}
