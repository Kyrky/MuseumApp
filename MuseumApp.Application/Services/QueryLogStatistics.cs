namespace MuseumApp.Application.Services;

public class QueryLogStatistics
{
    public int TotalQueries { get; set; }
    public double AverageExecutionTimeMs { get; set; }
    public long TotalExecutionTimeMs { get; set; }
    public int TotalAffectedRows { get; set; }
    public Dictionary<string, int> QueriesByType { get; set; } = new();
    public Dictionary<string, int> QueriesByTable { get; set; } = new();
    public Dictionary<string, int> QueriesByGroupByField { get; set; } = new();
    public DateTime LastQueryAt { get; set; }
    public DateTime FirstQueryAt { get; set; }
}