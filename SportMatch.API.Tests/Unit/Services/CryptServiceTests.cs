using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using SportMatch.API.Models;
using SportMatch.API.Services.Accounts;

namespace SportMatch.API.Tests.Unit.Services;

// unit tests: CryptService uses the real password hasher and token handler, only the configuration is in memory
public class CryptServiceTests
{
    private const string Key = "unit-test-signing-key-with-32-plus-chars";
    private const string Issuer = "SportMatch.Tests";

    private static IConfiguration Config(string? key = Key, string? issuer = Issuer)
    {
        var values = new Dictionary<string, string?> { ["Jwt:Key"] = key, ["Jwt:Issuer"] = issuer };
        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }

    private static CryptService CreateService(IConfiguration? config = null) =>
        new(config ?? Config(), new PasswordHasher<object>(), new JwtSecurityTokenHandler());

    [Fact]
    public void Constructor_MissingKey_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => CreateService(Config(key: null)));
    }

    [Fact]
    public void Constructor_MissingIssuer_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => CreateService(Config(issuer: null)));
    }

    [Fact]
    public void Hash_ReturnsValueDifferentFromPassword()
    {
        // act
        var hash = CreateService().Hash("secret");

        // assert
        Assert.False(string.IsNullOrEmpty(hash));
        Assert.NotEqual("secret", hash);
    }

    [Fact]
    public void Hash_SamePasswordTwice_ReturnsDifferentHashes()
    {
        // arrange (the hasher adds a random salt)
        var service = CreateService();

        // act + assert
        Assert.NotEqual(service.Hash("secret"), service.Hash("secret"));
    }

    [Fact]
    public void VerifyHash_CorrectPassword_ReturnsTrue()
    {
        // arrange
        var service = CreateService();
        var hash = service.Hash("secret");

        // act + assert
        Assert.True(service.VerifyHash("secret", hash));
    }

    [Fact]
    public void VerifyHash_WrongPassword_ReturnsFalse()
    {
        // arrange
        var service = CreateService();
        var hash = service.Hash("secret");

        // act + assert
        Assert.False(service.VerifyHash("Secret", hash));
    }

    [Fact]
    public void GenerateToken_ContainsUsernameAndIssuer()
    {
        // arrange
        var service = CreateService();

        // act
        var raw = service.GenerateToken(new Account { Id = 1, Username = "john" });
        var token = new JwtSecurityTokenHandler().ReadJwtToken(raw);

        // assert
        Assert.Equal(Issuer, token.Issuer);
        Assert.Equal("john", token.Claims.First(c => c.Type == ClaimTypes.Name).Value);
    }

    [Fact]
    public void GenerateToken_ExpiresInAboutTwoHours()
    {
        // arrange
        var service = CreateService();

        // act
        var raw = service.GenerateToken(new Account { Id = 1, Username = "john" });
        var token = new JwtSecurityTokenHandler().ReadJwtToken(raw);

        // assert
        var lifetime = token.ValidTo - DateTime.UtcNow;
        Assert.InRange(lifetime, TimeSpan.FromMinutes(119), TimeSpan.FromMinutes(121));
    }
}
