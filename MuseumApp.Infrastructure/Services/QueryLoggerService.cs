using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MuseumApp.Domain.Entity;
using MuseumApp.Application.Services;
using MuseumApp.Infrastructure.Persistence;

namespace MuseumApp.Infrastructure.Services;

public class QueryLoggerService : IQueryLoggerService
{
    private readonly AppDbContext _context;
    private readonly ILogger<QueryLoggerService> _logger;
    private readonly ICookieQueryStorageService _cookieStorage;

    public QueryLoggerService(AppDbContext context, ILogger<QueryLoggerService> logger, ICookieQueryStorageService? cookieStorage = null)
    {
        _context = context;
        _logger = logger;
        _cookieStorage = cookieStorage;
    }

    public async Task LogQueryAsync(
        string queryType,
        string queryText,
        string tableName,
        string groupByField,
        int executionTimeMs,
        int affectedRows,
        string? userAgent = null,
        string? ipAddress = null)
    {
        try
        {
            var queryLog = new QueryLog(
                queryType,
                queryText,
                tableName,
                groupByField,
                executionTimeMs,
                affectedRows,
                userAgent,
                ipAddress);

            // Try to save to database first
            try
            {
                _context.QueryLogs.Add(queryLog);
                await _context.SaveChangesAsync();
            }
            catch (Exception dbEx)
            {
                _logger.LogWarning(dbEx, "Database logging failed, using cookie fallback");
            }

            // Always store in cookies as fallback/backup
            if (_cookieStorage != null)
            {
                _cookieStorage.StoreQueryInCookie(queryLog);
            }

            _logger.LogDebug("Query logged: {QueryType} on {TableName} - {ExecutionTimeMs}ms", queryType, tableName, executionTimeMs);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to log query: {QueryType} on {TableName}", queryType, tableName);
        }
    }

    public async Task<IEnumerable<QueryLog>> GetQueryHistoryAsync(
        DateTime? startDate = null,
        DateTime? endDate = null,
        string? queryType = null,
        string? tableName = null,
        string? groupByField = null,
        int? page = null,
        int? pageSize = null)
    {
        try
        {
            var query = _context.QueryLogs.AsQueryable();

            if (startDate.HasValue)
                query = query.Where(q => q.ExecutedAt >= startDate.Value);

            if (endDate.HasValue)
                query = query.Where(q => q.ExecutedAt <= endDate.Value);

            if (!string.IsNullOrEmpty(queryType))
                query = query.Where(q => q.QueryType.Contains(queryType));

            if (!string.IsNullOrEmpty(tableName))
                query = query.Where(q => q.TableName.Contains(tableName));

            if (!string.IsNullOrEmpty(groupByField))
                query = query.Where(q => q.GroupByField.Contains(groupByField));

            query = query.OrderByDescending(q => q.ExecutedAt);

            if (page.HasValue && pageSize.HasValue)
            {
                if (page.Value > 0 && pageSize.Value > 0)
                {
                    var skip = (page.Value - 1) * pageSize.Value;
                    query = query.Skip(skip).Take(pageSize.Value);
                }
            }
            else if (pageSize.HasValue)
            {
                if (pageSize.Value > 0)
                {
                    query = query.Take(pageSize.Value);
                }
            }

            return await query.ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get query history");
            return Enumerable.Empty<QueryLog>();
        }
    }

    public async Task<QueryLogStatistics> GetQueryStatisticsAsync()
    {
        try
        {
            var allLogs = await _context.QueryLogs.ToListAsync();

            // If no data in database, try to get from cookies
            if (!allLogs.Any() && _cookieStorage != null)
            {
                _logger.LogInformation("No database query logs found, using cookie data");
                return _cookieStorage.GetStatisticsFromCookie();
            }

            if (!allLogs.Any())
            {
                return new QueryLogStatistics();
            }

            var stats = new QueryLogStatistics
            {
                TotalQueries = allLogs.Count,
                AverageExecutionTimeMs = allLogs.Average(q => q.ExecutionTimeMs),
                TotalExecutionTimeMs = allLogs.Sum(q => q.ExecutionTimeMs),
                TotalAffectedRows = allLogs.Sum(q => q.AffectedRows),
                LastQueryAt = allLogs.Max(q => q.ExecutedAt),
                FirstQueryAt = allLogs.Min(q => q.ExecutedAt)
            };

            stats.QueriesByType = allLogs
                .GroupBy(q => q.QueryType)
                .ToDictionary(g => g.Key, g => g.Count());

            stats.QueriesByTable = allLogs
                .GroupBy(q => q.TableName)
                .ToDictionary(g => g.Key, g => g.Count());

            stats.QueriesByGroupByField = allLogs
                .GroupBy(q => q.GroupByField)
                .ToDictionary(g => g.Key, g => g.Count());

            return stats;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get query statistics from database, trying cookies");
            // Fallback to cookie data if database fails
            if (_cookieStorage != null)
            {
                try
                {
                    return _cookieStorage.GetStatisticsFromCookie();
                }
                catch (Exception cookieEx)
                {
                    _logger.LogError(cookieEx, "Both database and cookie statistics failed");
                }
            }
            return new QueryLogStatistics();
        }
    }
}