using SportMatch.API.Extensions;
using SportMatch.API.Results;

namespace SportMatch.API.Tests.Unit.Extensions;

// unit tests: checks the text that the controller sends back for every result
public class GameLifecycleResultExtensionsTests
{
    [Theory]
    [InlineData(GameLifecycleResult.Success, "Success")]
    [InlineData(GameLifecycleResult.GameNotFound, "Game not found")]
    [InlineData(GameLifecycleResult.NotHost, "Only the host can end the game")]
    [InlineData(GameLifecycleResult.NotInProgress, "Game is not in progress")]
    [InlineData(GameLifecycleResult.CannotConfirm, "Game has already started or is already confirmed")]
    public void ToMessage_ReturnsMessageForResult(GameLifecycleResult result, string expected)
    {
        // act
        var message = result.ToMessage();

        // assert
        Assert.Equal(expected, message);
    }
}
