using System.Net;
using System.Net.Http.Json;
using SportMatch.API.DataTransferObjects.Requests;

namespace SportMatch.API.IntegrationTests;

public class AccountsTests
{
    private record ActiveUsersResponse(int ActiveUsers);

    [Fact]
    public async Task Register_UsernameTaken_Returns409()
    {
        await using var factory = new SportMatchFactory();
        var client = factory.CreateClient();
        await AuthHelper.RegisterAndLoginAsync(client, "player");

        var response = await client.PostAsJsonAsync("/accounts", new RegisterRequest("player", "password123"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Register_TooShortPassword_Returns400()
    {
        await using var factory = new SportMatchFactory();
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/accounts", new RegisterRequest("player", "short"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401()
    {
        await using var factory = new SportMatchFactory();
        var client = factory.CreateClient();
        await AuthHelper.RegisterAndLoginAsync(client, "player");

        var response = await client.PostAsJsonAsync("/accounts/login", new LoginRequest("player", "wrongpassword"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ChangePassword_WrongOldPassword_Returns401()
    {
        await using var factory = new SportMatchFactory();
        var client = factory.CreateClient();
        await AuthHelper.RegisterAndLoginAsync(client, "player");

        var response = await client.PutAsJsonAsync("/accounts/me/password", new ChangePasswordRequest("wrongpassword", "newpass456"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Logout_LoggedIn_UserIsNoLongerActive()
    {
        await using var factory = new SportMatchFactory();
        var client = factory.CreateClient();
        await AuthHelper.RegisterAndLoginAsync(client, "player");
        var before = await client.GetFromJsonAsync<ActiveUsersResponse>("/stats/active-users");

        var response = await client.PostAsync("/accounts/logout", null);
        var after = await client.GetFromJsonAsync<ActiveUsersResponse>("/stats/active-users");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, before!.ActiveUsers);
        Assert.Equal(0, after!.ActiveUsers);
    }
}
