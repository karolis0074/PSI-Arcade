using System.Net;
using System.Net.Http.Json;
using SportMatch.API.DataTransferObjects.Requests;
using SportMatch.API.DataTransferObjects.Responses;
using SportMatch.API.Models;

namespace SportMatch.API.IntegrationTests;

public class RecommendationsTests
{
    private static async Task<Game> CreateGameAsync(HttpClient client, int fieldId, DateTime startTime, int maxPlayers)
    {
        var response = await client.PostAsJsonAsync("/games", new CreateGameRequest(fieldId, startTime, maxPlayers));
        response.EnsureSuccessStatusCode();

        var game = await response.Content.ReadFromJsonAsync<Game>();
        return game!;
    }

    [Fact]
    public async Task GetRecommended_NotLoggedIn_Returns401()
    {
        await using var factory = new SportMatchFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/games/recommended");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetRecommended_OnlyLatitude_Returns400()
    {
        await using var factory = new SportMatchFactory();
        var client = factory.CreateClient();
        await AuthHelper.RegisterAndLoginAsync(client, "player");

        var response = await client.GetAsync("/games/recommended?lat=54.68");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetRecommended_InvalidLatitude_Returns400()
    {
        await using var factory = new SportMatchFactory();
        var client = factory.CreateClient();
        await AuthHelper.RegisterAndLoginAsync(client, "player");

        var response = await client.GetAsync("/games/recommended?lat=100&lng=25.28");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetRecommended_WithLocation_NearerGameIsFirst()
    {
        await using var factory = new SportMatchFactory();
        var host = factory.CreateClient();
        var player = factory.CreateClient();
        await AuthHelper.RegisterAndLoginAsync(host, "host");
        await AuthHelper.RegisterAndLoginAsync(player, "player");

        // field 29 is about 14 km away from field 1
        var startTime = DateTime.UtcNow.AddDays(1);
        await CreateGameAsync(host, 29, startTime, 4);
        await CreateGameAsync(host, 1, startTime, 4);

        // player stands right at field 1
        var games = await player.GetFromJsonAsync<List<RecommendedGame>>("/games/recommended?lat=54.7385459&lng=25.2377033");

        Assert.Equal(2, games!.Count);
        Assert.Equal(1, games[0].Game.FootballFieldId);
        Assert.Equal(0, games[0].DistanceKm);
        Assert.Equal(29, games[1].Game.FootballFieldId);
    }

    [Fact]
    public async Task GetRecommended_FullAndJoinedGames_AreNotShown()
    {
        await using var factory = new SportMatchFactory();
        var host = factory.CreateClient();
        var player = factory.CreateClient();
        var otherPlayer = factory.CreateClient();
        await AuthHelper.RegisterAndLoginAsync(host, "host");
        await AuthHelper.RegisterAndLoginAsync(player, "player");
        await AuthHelper.RegisterAndLoginAsync(otherPlayer, "other");

        // a day apart, because the same field can't have two games at the same time
        var startTime = DateTime.UtcNow.AddDays(1);
        var fullGame = await CreateGameAsync(host, 1, startTime, 2);
        var joinedGame = await CreateGameAsync(host, 1, startTime.AddDays(1), 4);
        var openGame = await CreateGameAsync(host, 1, startTime.AddDays(2), 4);
        var otherJoin = await otherPlayer.PostAsync($"/games/{fullGame.Id}/players", null);
        otherJoin.EnsureSuccessStatusCode();
        var playerJoin = await player.PostAsync($"/games/{joinedGame.Id}/players", null);
        playerJoin.EnsureSuccessStatusCode();

        var games = await player.GetFromJsonAsync<List<RecommendedGame>>("/games/recommended");

        var game = Assert.Single(games!);
        Assert.Equal(openGame.Id, game.Game.Id);
    }
}
