using System.Net.Http.Headers;
using System.Net.Http.Json;
using SportMatch.API.DataTransferObjects.Requests;

namespace SportMatch.API.IntegrationTests;

public static class AuthHelper
{
    private record LoginResponse(string Token);

    // registers a user and sends their token with every next request
    public static async Task RegisterAndLoginAsync(HttpClient client, string username)
    {
        var register = await client.PostAsJsonAsync("/accounts", new RegisterRequest(username, "password123"));
        register.EnsureSuccessStatusCode();

        var login = await client.PostAsJsonAsync("/accounts/login", new LoginRequest(username, "password123"));
        login.EnsureSuccessStatusCode();

        var body = await login.Content.ReadFromJsonAsync<LoginResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.Token);
    }
}
