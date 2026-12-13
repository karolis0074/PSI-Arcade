using SportMatch.API.Models;

namespace SportMatch.API.Results;

public enum ChatStatus
{
    Success,
    GameNotFound,
    NotPlayer,
    InvalidText
}

// Messages is set when reading succeeded, Message when sending succeeded
public record ChatResult(ChatStatus Status, IReadOnlyList<GameMessage>? Messages = null, GameMessage? Message = null);
