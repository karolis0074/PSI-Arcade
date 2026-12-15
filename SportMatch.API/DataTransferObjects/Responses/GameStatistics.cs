namespace SportMatch.API.DataTransferObjects.Responses;

public struct GameStatistics
{
    public int TotalGames { get; set; }
    public double AveragePlayers { get; set; }
    public int? MostPopularFieldId { get; set; }
    public int? MostPopularStartHour { get; set; }    // 0-23, Lithuanian time
    public int UniquePlayers { get; set; }
}
