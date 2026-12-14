using System.Net;
using System.Net.Http.Json;
using SportMatch.API.DataTransferObjects.Requests;
using SportMatch.API.Models;

namespace SportMatch.API.IntegrationTests;

public class GamesTests
{
    [Fact]
    public async Task GetAll_AfterCreate_ReturnsGame()
    {
        await using var factory = new SportMatchFactory();
        var host = factory.CreateClient();
        await AuthHelper.RegisterAndLoginAsync(host, "host");
        var game = await GameHelper.CreateGameAsync(host, 1, DateTime.UtcNow.AddDays(1), 4);

        var games = await host.GetFromJsonAsync<List<Game>>("/games");

        var only = Assert.Single(games!);
        Assert.Equal(game.Id, only.Id);
    }

    [Fact]
    public async Task GetById_UnknownId_Returns404()
    {
        await using var factory = new SportMatchFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/games/99999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Create_StartTimeInPast_Returns400()
    {
        await using var factory = new SportMatchFactory();
        var host = factory.CreateClient();
        await AuthHelper.RegisterAndLoginAsync(host, "host");

        var response = await host.PostAsJsonAsync("/games", new CreateGameRequest(1, DateTime.UtcNow.AddDays(-1), 4));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_UnknownField_Returns400()
    {
        await using var factory = new SportMatchFactory();
        var host = factory.CreateClient();
        await AuthHelper.RegisterAndLoginAsync(host, "host");

        var response = await host.PostAsJsonAsync("/games", new CreateGameRequest(99999, DateTime.UtcNow.AddDays(1), 4));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_MorePlayersThanFieldCapacity_Returns400()
    {
        await using var factory = new SportMatchFactory();
        var host = factory.CreateClient();
        await AuthHelper.RegisterAndLoginAsync(host, "host");

        // field 1 has capacity 22
        var response = await host.PostAsJsonAsync("/games", new CreateGameRequest(1, DateTime.UtcNow.AddDays(1), 23));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Delete_Host_GameIsDeleted()
    {
        await using var factory = new SportMatchFactory();
        var host = factory.CreateClient();
        await AuthHelper.RegisterAndLoginAsync(host, "host");
        var game = await GameHelper.CreateGameAsync(host, 1, DateTime.UtcNow.AddDays(1), 4);

        var response = await host.DeleteAsync($"/games/{game.Id}");
        var getAfterDelete = await host.GetAsync($"/games/{game.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, getAfterDelete.StatusCode);
    }

    [Fact]
    public async Task Delete_NotHost_Returns403()
    {
        await using var factory = new SportMatchFactory();
        var host = factory.CreateClient();
        var player = factory.CreateClient();
        await AuthHelper.RegisterAndLoginAsync(host, "host");
        await AuthHelper.RegisterAndLoginAsync(player, "player");
        var game = await GameHelper.CreateGameAsync(host, 1, DateTime.UtcNow.AddDays(1), 4);

        var response = await player.DeleteAsync($"/games/{game.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Delete_UnknownGame_Returns404()
    {
        await using var factory = new SportMatchFactory();
        var host = factory.CreateClient();
        await AuthHelper.RegisterAndLoginAsync(host, "host");

        var response = await host.DeleteAsync("/games/99999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
