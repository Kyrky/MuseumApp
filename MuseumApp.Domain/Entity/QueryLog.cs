namespace MuseumApp.Domain.Entity;

public class QueryLog
{
    public Guid Id { get; private set; }
    public string QueryType { get; private set; }
    public string QueryText { get; private set; }
    public string TableName { get; private set; }
    public string GroupByField { get; private set; }
    public int ExecutionTimeMs { get; private set; }
    public int AffectedRows { get; private set; }
    public DateTime ExecutedAt { get; private set; }
    public string? UserAgent { get; private set; }
    public string? IpAddress { get; private set; }

    public QueryLog(
        string queryType,
        string queryText,
        string tableName,
        string groupByField,
        int executionTimeMs,
        int affectedRows,
        string? userAgent = null,
        string? ipAddress = null)
    {
        Id = Guid.NewGuid();
        QueryType = queryType ?? throw new ArgumentNullException(nameof(queryType));
        QueryText = queryText ?? throw new ArgumentNullException(nameof(queryText));
        TableName = tableName ?? throw new ArgumentNullException(nameof(tableName));
        GroupByField = groupByField ?? throw new ArgumentNullException(nameof(groupByField));
        ExecutionTimeMs = executionTimeMs;
        AffectedRows = affectedRows;
        ExecutedAt = DateTime.UtcNow;
        UserAgent = userAgent;
        IpAddress = ipAddress;
    }
}