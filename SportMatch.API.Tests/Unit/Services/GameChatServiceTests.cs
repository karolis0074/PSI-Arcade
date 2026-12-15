using NSubstitute;
using SportMatch.API.Common;
using SportMatch.API.Models;
using SportMatch.API.Repositories;
using SportMatch.API.Results;
using SportMatch.API.Services.Games;

namespace SportMatch.API.Tests.Unit.Services;

// unit tests: GameChatService gets fake repositories and a fake clock
public class GameChatServiceTests
{
    private const int GameId = 1;
    private const int MissingGameId = 999;

    private static readonly DateTime Now = new(2026, 12, 13, 18, 0, 0, DateTimeKind.Utc);

    private readonly IGameRepository _gameRepository = Substitute.For<IGameRepository>();
    private readonly IGameMessageRepository _messageRepository = Substitute.For<IGameMessageRepository>();
    private readonly IClock _clock = Substitute.For<IClock>();
    private readonly GameChatService _service;

    public GameChatServiceTests()
    {
        _clock.UtcNow.Returns(Now);
        _gameRepository.GetByIdAsync(MissingGameId).Returns((Game?)null);
        _service = new GameChatService(_gameRepository, _messageRepository, _clock);
    }

    // a game with the host and "jonas" as players
    private void AddGame()
    {
        var game = new Game
        {
            Id = GameId,
            FootballFieldId = 1,
            CreatedByUsername = "host",
            StartTime = Now.AddDays(1),
            MaxPlayers = 10,
            JoinedUsernames = new List<string> { "host", "jonas" }
        };
        _gameRepository.GetByIdAsync(GameId).Returns(game);
    }

    // ---------- GetMessages ----------

    [Fact]
    public async Task GetMessages_GameDoesNotExist_ReturnsGameNotFound()
    {
        var result = await _service.GetMessagesAsync(MissingGameId, "jonas", 0);

        Assert.Equal(ChatStatus.GameNotFound, result.Status);
        Assert.Null(result.Messages);
    }

    [Fact]
    public async Task GetMessages_UserNotInGame_ReturnsNotPlayer()
    {
        AddGame();

        var result = await _service.GetMessagesAsync(GameId, "petras", 0);

        Assert.Equal(ChatStatus.NotPlayer, result.Status);
        await _messageRepository.DidNotReceive().GetForGameAsync(Arg.Any<int>(), Arg.Any<int>(), Arg.Any<int>());
    }

    [Fact]
    public async Task GetMessages_Player_ReturnsMessagesAfterGivenId()
    {
        AddGame();
        var messages = new List<GameMessage> { new() { Id = 6, GameId = GameId, Username = "host", Text = "Labas" } };
        _messageRepository.GetForGameAsync(GameId, 5, GameChatService.PageSize).Returns(messages);

        var result = await _service.GetMessagesAsync(GameId, "jonas", 5);

        Assert.Equal(ChatStatus.Success, result.Status);
        Assert.Same(messages, result.Messages);
    }

    [Fact]
    public async Task GetMessages_UsernameInOtherCase_IsStillPlayer()
    {
        AddGame();
        _messageRepository.GetForGameAsync(GameId, 0, GameChatService.PageSize).Returns(new List<GameMessage>());

        var result = await _service.GetMessagesAsync(GameId, "JONAS", 0);

        Assert.Equal(ChatStatus.Success, result.Status);
    }

    [Fact]
    public async Task GetMessages_NegativeAfterId_AsksFromZero()
    {
        AddGame();
        _messageRepository.GetForGameAsync(GameId, 0, GameChatService.PageSize).Returns(new List<GameMessage>());

        await _service.GetMessagesAsync(GameId, "jonas", -10);

        await _messageRepository.Received(1).GetForGameAsync(GameId, 0, GameChatService.PageSize);
    }

    // ---------- Send ----------

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Send_EmptyText_ReturnsInvalidText(string text)
    {
        AddGame();

        var result = await _service.SendAsync(GameId, "jonas", text);

        Assert.Equal(ChatStatus.InvalidText, result.Status);
        await _messageRepository.DidNotReceive().AddAsync(Arg.Any<GameMessage>());
    }

    [Fact]
    public async Task Send_TextTooLong_ReturnsInvalidText()
    {
        AddGame();

        var result = await _service.SendAsync(GameId, "jonas", new string('a', GameMessage.MaxTextLength + 1));

        Assert.Equal(ChatStatus.InvalidText, result.Status);
        await _messageRepository.DidNotReceive().AddAsync(Arg.Any<GameMessage>());
    }

    [Fact]
    public async Task Send_GameDoesNotExist_ReturnsGameNotFound()
    {
        var result = await _service.SendAsync(MissingGameId, "jonas", "Labas");

        Assert.Equal(ChatStatus.GameNotFound, result.Status);
    }

    [Fact]
    public async Task Send_UserNotInGame_ReturnsNotPlayer()
    {
        AddGame();

        var result = await _service.SendAsync(GameId, "petras", "Labas");

        Assert.Equal(ChatStatus.NotPlayer, result.Status);
        await _messageRepository.DidNotReceive().AddAsync(Arg.Any<GameMessage>());
    }

    [Fact]
    public async Task Send_Player_SavesTrimmedMessageWithCurrentTime()
    {
        AddGame();

        var result = await _service.SendAsync(GameId, "jonas", "  Vėluosiu 5 min  ");

        Assert.Equal(ChatStatus.Success, result.Status);
        Assert.NotNull(result.Message);
        Assert.Equal(GameId, result.Message.GameId);
        Assert.Equal("jonas", result.Message.Username);
        Assert.Equal("Vėluosiu 5 min", result.Message.Text);
        Assert.Equal(Now, result.Message.SentAt);
        await _messageRepository.Received(1).AddAsync(result.Message);
    }
}
