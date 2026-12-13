using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportMatch.API.DataTransferObjects.Requests;
using SportMatch.API.Results;
using SportMatch.API.Services.Games;

namespace SportMatch.API.Controllers;

// the game chat, only for players of that game
[ApiController]
[Authorize]
[Route("games")]
public class GameChatController : ControllerBase
{
    private readonly IGameChatService _chat;

    public GameChatController(IGameChatService chat)
    {
        _chat = chat;
    }

    private string GetUsername() => User.Identity!.Name!;

    // GET /games/1/messages?after=42
    // "after" is the last message id the client already has, so polling only returns new ones
    [HttpGet("{id:int}/messages")]
    public async Task<IActionResult> GetMessages(int id, [FromQuery] int after = 0)
    {
        var result = await _chat.GetMessagesAsync(id, GetUsername(), after);

        return result.Status switch
        {
            ChatStatus.Success => Ok(result.Messages),
            _ => ToError(result.Status)
        };
    }

    // POST /games/1/messages
    [HttpPost("{id:int}/messages")]
    public async Task<IActionResult> Send(int id, SendMessageRequest request)
    {
        var result = await _chat.SendAsync(id, GetUsername(), request.Text);

        return result.Status switch
        {
            ChatStatus.Success => Ok(result.Message),
            _ => ToError(result.Status)
        };
    }

    private IActionResult ToError(ChatStatus status) => status switch
    {
        ChatStatus.GameNotFound => NotFound("Game not found"),
        ChatStatus.NotPlayer => StatusCode(StatusCodes.Status403Forbidden, "Only players of this game can use its chat"),
        ChatStatus.InvalidText => BadRequest("Message must be 1-500 characters long"),
        _ => StatusCode(500)
    };
}
