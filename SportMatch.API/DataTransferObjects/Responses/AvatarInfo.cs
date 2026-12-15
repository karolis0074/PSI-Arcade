namespace SportMatch.API.DataTransferObjects.Responses;

// a user that has a profile photo, Version changes every time the photo changes
public record AvatarInfo(string Username, long Version)
{
    // SQLite gives DateTime back without a kind, every time in the database is UTC
    public static long VersionOf(DateTime updatedAt) =>
        new DateTimeOffset(DateTime.SpecifyKind(updatedAt, DateTimeKind.Utc)).ToUnixTimeMilliseconds();
}
