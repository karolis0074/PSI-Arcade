using SportMatch.API.Results;

namespace SportMatch.API.Extensions;

public static class GameLifecycleResultExtensions
{
    // text that is sent back when confirming or ending a game fails
    public static string ToMessage(this GameLifecycleResult result)
    {
        if (result == GameLifecycleResult.GameNotFound)
            return "Game not found";

        if (result == GameLifecycleResult.NotHost)
            return "Only the host can end the game";

        if (result == GameLifecycleResult.NotInProgress)
            return "Game is not in progress";

        if (result == GameLifecycleResult.CannotConfirm)
            return "Game has already started or is already confirmed";

        return "Success";
    }
}
