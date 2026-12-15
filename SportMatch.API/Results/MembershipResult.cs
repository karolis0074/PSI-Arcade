namespace SportMatch.API.Results;

public enum MembershipResult
{
    Success,
    GameNotFound,
    GameStarted,
    AlreadyJoined,
    GameFull,
    GameConfirmed,
    NotJoined,
    HostCannotLeave,
    NotHost,
    CannotKickHost
}
