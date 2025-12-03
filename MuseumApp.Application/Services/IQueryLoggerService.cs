using MuseumApp.Domain.Entity;

namespace MuseumApp.Application.Services;

public interface IQueryLoggerService
{
    Task LogQueryAsync(
        string queryType,
        string queryText,
        string tableName,
        string groupByField,
        int executionTimeMs,
        int affectedRows,
        string? userAgent = null,
        string? ipAddress = null);

    Task<IEnumerable<QueryLog>> GetQueryHistoryAsync(
        DateTime? startDate = null,
        DateTime? endDate = null,
        string? queryType = null,
        string? tableName = null,
        string? groupByField = null,
        int? page = null,
        int? pageSize = null);

    Task<QueryLogStatistics> GetQueryStatisticsAsync();
}