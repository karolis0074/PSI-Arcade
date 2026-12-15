namespace SportMatch.API.Utilities;

public static class LocalTime
{
    private static readonly TimeZoneInfo Lithuania = TimeZoneInfo.FindSystemTimeZoneById("Europe/Vilnius");

    // games are stored in UTC, but "popular time" only makes sense in Lithuanian time
    public static int HourOf(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Lithuania).Hour;
}
