using System.Net.Http.Json;
using SportMatch.API.DataTransferObjects.Requests;
using SportMatch.API.Models;

namespace SportMatch.API.IntegrationTests;

public static class GameHelper
{
    public static async Task<Game> CreateGameAsync(HttpClient client, int fieldId, DateTime startTime, int maxPlayers)
    {
        var response = await client.PostAsJsonAsync("/games", new CreateGameRequest(fieldId, startTime, maxPlayers));
        response.EnsureSuccessStatusCode();

        var game = await response.Content.ReadFromJsonAsync<Game>();
        return game!;
    }
}
