using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using SportMatch.API.Controllers;
using SportMatch.API.DataTransferObjects.Requests;
using SportMatch.API.Models;
using SportMatch.API.Results;
using SportMatch.API.Services.Games;

namespace SportMatch.API.Tests.Unit.Controllers;

// unit tests: GameChatController gets a fake chat service, so only the status code mapping is tested
public class GameChatControllerTests
{
    private readonly IGameChatService _chat = Substitute.For<IGameChatService>();

    private GameChatController CreateController(string username = "jonas")
    {
        var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.Name, username) }, "TestAuth");

        return new GameChatController(_chat)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
            }
        };
    }

    [Fact]
    public async Task GetMessages_Success_ReturnsOkWithMessages()
    {
        var messages = new List<GameMessage> { new() { Id = 1, GameId = 1, Username = "jonas", Text = "Labas" } };
        _chat.GetMessagesAsync(1, "jonas", 0).Returns(new ChatResult(ChatStatus.Success, Messages: messages));

        var result = await CreateController().GetMessages(1);

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Same(messages, ok.Value);
    }

    [Fact]
    public async Task GetMessages_PassesAfterIdAndUsernameFromToken()
    {
        _chat.GetMessagesAsync(1, "petras", 42).Returns(new ChatResult(ChatStatus.Success, Messages: new List<GameMessage>()));

        await CreateController("petras").GetMessages(1, 42);

        await _chat.Received(1).GetMessagesAsync(1, "petras", 42);
    }

    [Fact]
    public async Task GetMessages_GameNotFound_ReturnsNotFound()
    {
        _chat.GetMessagesAsync(1, "jonas", 0).Returns(new ChatResult(ChatStatus.GameNotFound));

        var result = await CreateController().GetMessages(1);

        Assert.IsType<NotFoundObjectResult>(result);
    }

    [Fact]
    public async Task GetMessages_NotPlayer_Returns403()
    {
        _chat.GetMessagesAsync(1, "jonas", 0).Returns(new ChatResult(ChatStatus.NotPlayer));

        var result = await CreateController().GetMessages(1);

        var status = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, status.StatusCode);
    }

    [Fact]
    public async Task Send_Success_ReturnsOkWithMessage()
    {
        var message = new GameMessage { Id = 7, GameId = 1, Username = "jonas", Text = "Labas" };
        _chat.SendAsync(1, "jonas", "Labas").Returns(new ChatResult(ChatStatus.Success, Message: message));

        var result = await CreateController().Send(1, new SendMessageRequest("Labas"));

        var ok = Assert.IsType<OkObjectResult>(result);
        Assert.Same(message, ok.Value);
    }

    [Fact]
    public async Task Send_InvalidText_ReturnsBadRequest()
    {
        _chat.SendAsync(1, "jonas", " ").Returns(new ChatResult(ChatStatus.InvalidText));

        var result = await CreateController().Send(1, new SendMessageRequest(" "));

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task Send_NotPlayer_Returns403()
    {
        _chat.SendAsync(1, "jonas", "Labas").Returns(new ChatResult(ChatStatus.NotPlayer));

        var result = await CreateController().Send(1, new SendMessageRequest("Labas"));

        var status = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status403Forbidden, status.StatusCode);
    }
}
