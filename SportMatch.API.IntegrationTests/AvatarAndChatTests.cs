using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using SportMatch.API.DataTransferObjects.Requests;
using SportMatch.API.DataTransferObjects.Responses;
using SportMatch.API.Models;

namespace SportMatch.API.IntegrationTests;

public class AvatarAndChatTests
{
    private record LoginResponse(string Token);

    private static readonly byte[] Jpeg = { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46 };

    private static async Task RegisterAndLoginAsync(HttpClient client, string username)
    {
        var register = await client.PostAsJsonAsync("/accounts", new RegisterRequest(username, "password123"));
        register.EnsureSuccessStatusCode();

        var login = await client.PostAsJsonAsync("/accounts/login", new LoginRequest(username, "password123"));
        login.EnsureSuccessStatusCode();

        var body = await login.Content.ReadFromJsonAsync<LoginResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.Token);
    }

    private static MultipartFormDataContent PhotoForm(byte[] data)
    {
        var file = new ByteArrayContent(data);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        return new MultipartFormDataContent { { file, "file", "photo.jpg" } };
    }

    [Fact]
    public async Task Avatar_UploadReadAndRemove_WorksEndToEnd()
    {
        // arrange
        await using var factory = new SportMatchFactory();
        var user = factory.CreateClient();
        var anonymous = factory.CreateClient();
        await RegisterAndLoginAsync(user, "jonas");

        // act
        var withoutLogin = await anonymous.PutAsync("/accounts/me/avatar", PhotoForm(Jpeg));
        var notAnImage = await user.PutAsync("/accounts/me/avatar", PhotoForm("hello"u8.ToArray()));
        var upload = await user.PutAsync("/accounts/me/avatar", PhotoForm(Jpeg));
        var infos = await anonymous.GetFromJsonAsync<List<AvatarInfo>>("/accounts/avatars");
        var photo = await anonymous.GetAsync($"/accounts/JONAS/avatar?v={infos![0].Version}");
        var photoBytes = await photo.Content.ReadAsByteArrayAsync();
        var remove = await user.DeleteAsync("/accounts/me/avatar");
        var afterRemove = await anonymous.GetAsync("/accounts/jonas/avatar");
        var infosAfterRemove = await anonymous.GetFromJsonAsync<List<AvatarInfo>>("/accounts/avatars");

        // assert
        Assert.Equal(HttpStatusCode.Unauthorized, withoutLogin.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, notAnImage.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, upload.StatusCode);
        Assert.Single(infos);
        Assert.Equal("jonas", infos[0].Username);
        Assert.Equal(HttpStatusCode.OK, photo.StatusCode);
        Assert.Equal("image/jpeg", photo.Content.Headers.ContentType?.MediaType);
        Assert.Equal(Jpeg, photoBytes);
        Assert.Equal(HttpStatusCode.NoContent, remove.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, afterRemove.StatusCode);
        Assert.Empty(infosAfterRemove!);
    }

    [Fact]
    public async Task Chat_OnlyPlayersCanReadAndWrite()
    {
        // arrange
        await using var factory = new SportMatchFactory();
        var host = factory.CreateClient();
        var player = factory.CreateClient();
        await RegisterAndLoginAsync(host, "host");
        await RegisterAndLoginAsync(player, "player");

        var create = await host.PostAsJsonAsync("/games", new CreateGameRequest(1, DateTime.UtcNow.AddDays(1), 4));
        create.EnsureSuccessStatusCode();
        var game = await create.Content.ReadFromJsonAsync<Game>();
        var url = $"/games/{game!.Id}/messages";

        // act
        var readBeforeJoin = await player.GetAsync(url);
        var sendBeforeJoin = await player.PostAsJsonAsync(url, new SendMessageRequest("Labas"));
        var hostSend = await host.PostAsJsonAsync(url, new SendMessageRequest("Kas atneš kamuolį?"));
        var first = await hostSend.Content.ReadFromJsonAsync<GameMessage>();

        (await player.PostAsync($"/games/{game.Id}/players", null)).EnsureSuccessStatusCode();
        var playerSend = await player.PostAsJsonAsync(url, new SendMessageRequest("  Aš atnešiu  "));
        var all = await host.GetFromJsonAsync<List<GameMessage>>(url);
        var onlyNew = await player.GetFromJsonAsync<List<GameMessage>>($"{url}?after={first!.Id}");

        (await player.DeleteAsync($"/games/{game.Id}/players/me")).EnsureSuccessStatusCode();
        var readAfterLeave = await player.GetAsync(url);
        var missingGame = await host.GetAsync("/games/999999/messages");

        // assert
        Assert.Equal(HttpStatusCode.Forbidden, readBeforeJoin.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, sendBeforeJoin.StatusCode);
        Assert.Equal(HttpStatusCode.OK, hostSend.StatusCode);
        Assert.Equal(HttpStatusCode.OK, playerSend.StatusCode);
        Assert.Equal(new[] { "Kas atneš kamuolį?", "Aš atnešiu" }, all!.Select(m => m.Text));
        Assert.Equal(new[] { "player" }, onlyNew!.Select(m => m.Username));
        Assert.Equal(HttpStatusCode.Forbidden, readAfterLeave.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingGame.StatusCode);
    }

    [Fact]
    public async Task Chat_DeletingGameDeletesItsMessages()
    {
        // arrange
        await using var factory = new SportMatchFactory();
        var host = factory.CreateClient();
        await RegisterAndLoginAsync(host, "host");

        var create = await host.PostAsJsonAsync("/games", new CreateGameRequest(1, DateTime.UtcNow.AddDays(1), 4));
        var game = await create.Content.ReadFromJsonAsync<Game>();
        (await host.PostAsJsonAsync($"/games/{game!.Id}/messages", new SendMessageRequest("Labas"))).EnsureSuccessStatusCode();

        // act
        var delete = await host.DeleteAsync($"/games/{game.Id}");
        var afterDelete = await host.GetAsync($"/games/{game.Id}/messages");

        // assert
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, afterDelete.StatusCode);
    }
}
