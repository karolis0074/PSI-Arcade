using System.Net;
using System.Net.Http.Json;
using SportMatch.API.Models;

namespace SportMatch.API.IntegrationTests;

public class MembershipTests
{
    [Fact]
    public async Task Join_NotLoggedIn_Returns401()
    {
        await using var factory = new SportMatchFactory();
        var host = factory.CreateClient();
        var guest = factory.CreateClient();
        await AuthHelper.RegisterAndLoginAsync(host, "host");
        var game = await GameHelper.CreateGameAsync(host, 1, DateTime.UtcNow.AddDays(1), 4);

        var response = await guest.PostAsync($"/games/{game.Id}/players", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Join_UnknownGame_Returns404()
    {
        await using var factory = new SportMatchFactory();
        var player = factory.CreateClient();
        await AuthHelper.RegisterAndLoginAsync(player, "player");

        var response = await player.PostAsync("/games/99999/players", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Join_AlreadyJoined_Returns400()
    {
        await using var factory = new SportMatchFactory();
        var host = factory.CreateClient();
        await AuthHelper.RegisterAndLoginAsync(host, "host");
        var game = await GameHelper.CreateGameAsync(host, 1, DateTime.UtcNow.AddDays(1), 4);

        var response = await host.PostAsync($"/games/{game.Id}/players", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Join_FullGame_Returns400()
    {
        await using var factory = new SportMatchFactory();
        var host = factory.CreateClient();
        var player = factory.CreateClient();
        var otherPlayer = factory.CreateClient();
        await AuthHelper.RegisterAndLoginAsync(host, "host");
        await AuthHelper.RegisterAndLoginAsync(player, "player");
        await AuthHelper.RegisterAndLoginAsync(otherPlayer, "other");
        var game = await GameHelper.CreateGameAsync(host, 1, DateTime.UtcNow.AddDays(1), 2);
        var otherJoin = await otherPlayer.PostAsync($"/games/{game.Id}/players", null);
        otherJoin.EnsureSuccessStatusCode();

        var response = await player.PostAsync($"/games/{game.Id}/players", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Leave_NotJoined_Returns400()
    {
        await using var factory = new SportMatchFactory();
        var host = factory.CreateClient();
        var player = factory.CreateClient();
        await AuthHelper.RegisterAndLoginAsync(host, "host");
        await AuthHelper.RegisterAndLoginAsync(player, "player");
        var game = await GameHelper.CreateGameAsync(host, 1, DateTime.UtcNow.AddDays(1), 4);

        var response = await player.DeleteAsync($"/games/{game.Id}/players/me");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Leave_Host_Returns400()
    {
        await using var factory = new SportMatchFactory();
        var host = factory.CreateClient();
        await AuthHelper.RegisterAndLoginAsync(host, "host");
        var game = await GameHelper.CreateGameAsync(host, 1, DateTime.UtcNow.AddDays(1), 4);

        var response = await host.DeleteAsync($"/games/{game.Id}/players/me");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Leave_UnknownGame_Returns404()
    {
        await using var factory = new SportMatchFactory();
        var player = factory.CreateClient();
        await AuthHelper.RegisterAndLoginAsync(player, "player");

        var response = await player.DeleteAsync("/games/99999/players/me");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Kick_HostKicksPlayer_PlayerIsRemoved()
    {
        await using var factory = new SportMatchFactory();
        var host = factory.CreateClient();
        var player = factory.CreateClient();
        await AuthHelper.RegisterAndLoginAsync(host, "host");
        await AuthHelper.RegisterAndLoginAsync(player, "player");
        var game = await GameHelper.CreateGameAsync(host, 1, DateTime.UtcNow.AddDays(1), 4);
        var join = await player.PostAsync($"/games/{game.Id}/players", null);
        join.EnsureSuccessStatusCode();

        var response = await host.DeleteAsync($"/games/{game.Id}/players/player");
        var updated = await response.Content.ReadFromJsonAsync<Game>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("player", updated!.JoinedUsernames);
    }

    [Fact]
    public async Task Kick_NotHost_Returns403()
    {
        await using var factory = new SportMatchFactory();
        var host = factory.CreateClient();
        var player = factory.CreateClient();
        await AuthHelper.RegisterAndLoginAsync(host, "host");
        await AuthHelper.RegisterAndLoginAsync(player, "player");
        var game = await GameHelper.CreateGameAsync(host, 1, DateTime.UtcNow.AddDays(1), 4);

        var response = await player.DeleteAsync($"/games/{game.Id}/players/host");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Kick_Host_Returns400()
    {
        await using var factory = new SportMatchFactory();
        var host = factory.CreateClient();
        await AuthHelper.RegisterAndLoginAsync(host, "host");
        var game = await GameHelper.CreateGameAsync(host, 1, DateTime.UtcNow.AddDays(1), 4);

        var response = await host.DeleteAsync($"/games/{game.Id}/players/host");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Kick_PlayerNotInGame_Returns400()
    {
        await using var factory = new SportMatchFactory();
        var host = factory.CreateClient();
        await AuthHelper.RegisterAndLoginAsync(host, "host");
        var game = await GameHelper.CreateGameAsync(host, 1, DateTime.UtcNow.AddDays(1), 4);

        var response = await host.DeleteAsync($"/games/{game.Id}/players/nobody");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetSpots_UnknownGame_Returns404()
    {
        await using var factory = new SportMatchFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/games/99999/spots");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
