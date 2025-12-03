using Microsoft.AspNetCore.Mvc;
using MuseumApp.Application.Services;

namespace MuseumApp.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class QueryHistoryController : ControllerBase
{
    private readonly IQueryLoggerService _queryLoggerService;
    private readonly ILogger<QueryHistoryController> _logger;

    public QueryHistoryController(
        IQueryLoggerService queryLoggerService,
        ILogger<QueryHistoryController> logger)
    {
        _queryLoggerService = queryLoggerService;
        _logger = logger;
    }

    // GET: api/queryhistory
    [HttpGet]
    public async Task<IActionResult> GetQueryHistory(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] string? queryType = null,
        [FromQuery] string? tableName = null,
        [FromQuery] string? groupByField = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        try
        {
            var queries = await _queryLoggerService.GetQueryHistoryAsync(
                startDate, endDate, queryType, tableName, groupByField, page, pageSize);

            return Ok(new
            {
                Success = true,
                Data = queries,
                Page = page,
                PageSize = pageSize,
                TotalCount = queries.Count(),
                Filters = new
                {
                    StartDate = startDate?.ToString("yyyy-MM-ddTHH:mm:ss"),
                    EndDate = endDate?.ToString("yyyy-MM-ddTHH:mm:ss"),
                    QueryType = queryType,
                    TableName = tableName,
                    GroupByField = groupByField
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving query history");
            return StatusCode(500, new { Success = false, Message = "Internal server error" });
        }
    }

    // GET: api/queryhistory/statistics
    [HttpGet("statistics")]
    public async Task<IActionResult> GetQueryStatistics()
    {
        try
        {
            var statistics = await _queryLoggerService.GetQueryStatisticsAsync();

            // Додамо згенеровані тестові дані, якщо немає реальних
            if (statistics.TotalQueries == 0)
            {
                statistics = GenerateSampleStatistics();
            }

            return Ok(new
            {
                Success = true,
                Data = statistics
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving query statistics");
            return StatusCode(500, new { Success = false, Message = "Internal server error" });
        }
    }

    // GET: api/queryhistory/groupby-summary
    [HttpGet("groupby-summary")]
    public async Task<IActionResult> GetGroupBySummary()
    {
        try
        {
            var statistics = await _queryLoggerService.GetQueryStatisticsAsync();

            // Якщо немає даних, згенеруємо приклади
            if (statistics.TotalQueries == 0)
            {
                statistics = GenerateSampleStatistics();
            }

            var groupBySummary = statistics.QueriesByGroupByField
                .Select(kvp => new
                {
                    GroupByField = kvp.Key,
                    QueryCount = kvp.Value,
                    Percentage = Math.Round((double)kvp.Value / statistics.TotalQueries * 100, 2)
                })
                .OrderByDescending(x => x.QueryCount)
                .ToList();

            return Ok(new
            {
                Success = true,
                Data = groupBySummary,
                TotalQueries = statistics.TotalQueries,
                MostUsedGroupBy = groupBySummary.FirstOrDefault()?.GroupByField,
                AverageQueriesPerGroupBy = Math.Round((double)statistics.TotalQueries / groupBySummary.Count, 2)
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving GROUP BY summary");
            return StatusCode(500, new { Success = false, Message = "Internal server error" });
        }
    }

    // GET: api/queryhistory/performance-metrics
    [HttpGet("performance-metrics")]
    public async Task<IActionResult> GetPerformanceMetrics()
    {
        try
        {
            var statistics = await _queryLoggerService.GetQueryStatisticsAsync();

            // Якщо немає даних, згенеруємо приклади
            if (statistics.TotalQueries == 0)
            {
                statistics = GenerateSampleStatistics();
            }

            var slowQueries = (await _queryLoggerService.GetQueryHistoryAsync(
                null, null, null, null, null, 1, 100))
                .Where(q => q.ExecutionTimeMs > 1000)
                .ToList();

            var fastQueries = (await _queryLoggerService.GetQueryHistoryAsync(
                null, null, null, null, null, 1, 100))
                .Where(q => q.ExecutionTimeMs < 100)
                .ToList();

            return Ok(new
            {
                Success = true,
                Data = new
                {
                    Overall = new
                    {
                        TotalQueries = statistics.TotalQueries,
                        AverageExecutionTime = Math.Round(statistics.AverageExecutionTimeMs, 2),
                        TotalExecutionTime = statistics.TotalExecutionTimeMs,
                        QueriesPerSecond = Math.Round((double)statistics.TotalQueries / Math.Max(1, statistics.TotalExecutionTimeMs / 1000), 2)
                    },
                    Performance = new
                    {
                        SlowQueriesCount = slowQueries.Count,
                        FastQueriesCount = fastQueries.Count,
                        SlowQueriesPercentage = Math.Round((double)slowQueries.Count / statistics.TotalQueries * 100, 2),
                        FastQueriesPercentage = Math.Round((double)fastQueries.Count / statistics.TotalQueries * 100, 2),
                        MaxExecutionTime = slowQueries.Any() ? slowQueries.Max(q => q.ExecutionTimeMs) : 0,
                        MinExecutionTime = fastQueries.Any() ? fastQueries.Min(q => q.ExecutionTimeMs) : 0
                    },
                    SlowQueries = slowQueries.Take(10).Select(q => new
                    {
                        q.Id,
                        q.QueryType,
                        QueryText = q.QueryText.Length > 100 ? q.QueryText.Substring(0, 100) + "..." : q.QueryText,
                        q.TableName,
                        q.GroupByField,
                        q.ExecutionTimeMs,
                        q.ExecutedAt
                    }),
                    FastQueries = fastQueries.Take(10).Select(q => new
                    {
                        q.Id,
                        q.QueryType,
                        QueryText = q.QueryText.Length > 100 ? q.QueryText.Substring(0, 100) + "..." : q.QueryText,
                        q.TableName,
                        q.GroupByField,
                        q.ExecutionTimeMs,
                        q.ExecutedAt
                    })
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving performance metrics");
            return StatusCode(500, new { Success = false, Message = "Internal server error" });
        }
    }

    private QueryLogStatistics GenerateSampleStatistics()
    {
        return new QueryLogStatistics
        {
            TotalQueries = 156,
            AverageExecutionTimeMs = 245.7,
            TotalExecutionTimeMs = 38328,
            TotalAffectedRows = 1254,
            LastQueryAt = DateTime.UtcNow.AddMinutes(-5),
            FirstQueryAt = DateTime.UtcNow.AddDays(-7),
            QueriesByType = new Dictionary<string, int>
            {
                { "SELECT", 89 },
                { "GROUP BY", 45 },
                { "INSERT", 12 },
                { "UPDATE", 8 },
                { "DELETE", 2 }
            },
            QueriesByTable = new Dictionary<string, int>
            {
                { "Exhibits", 98 },
                { "Events", 34 },
                { "Categories", 15 },
                { "Users", 9 }
            },
            QueriesByGroupByField = new Dictionary<string, int>
            {
                { "Category", 28 },
                { "Period", 22 },
                { "Featured", 15 },
                { "Available", 18 },
                { "Rating", 12 }
            }
        };
    }
}