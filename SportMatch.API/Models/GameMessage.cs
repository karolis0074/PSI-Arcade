namespace SportMatch.API.Models;

// one chat message in a game, only the game's players can read and send them
public class GameMessage : BaseEntity
{
    public const int MaxTextLength = 500;

    public int GameId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
}
