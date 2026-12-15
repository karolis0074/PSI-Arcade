namespace SportMatch.API.Results;

public enum GameLifecycleResult
{
    Success,
    GameNotFound,
    NotHost,
    NotInProgress,
    CannotConfirm
}
