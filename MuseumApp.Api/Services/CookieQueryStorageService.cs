using Microsoft.AspNetCore.Http;
using System.Text.Json;
using MuseumApp.Domain.Entity;
using MuseumApp.Application.Services;

namespace MuseumApp.Api.Services;

public class CookieQueryStorageService : ICookieQueryStorageService
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private const string CookieName = "Museum_Query_History";
    private const int MaxCookieSize = 4000; // Leave some room for HTTP headers
    private const int MaxQueriesInCookie = 50;

    public CookieQueryStorageService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public void StoreQueryInCookie(QueryLog queryLog)
    {
        try
        {
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext == null) return;

            var existingQueries = GetQueriesFromCookie().ToList();
            existingQueries.Insert(0, queryLog);

            // Keep only the most recent queries to fit in cookie size limits
            if (existingQueries.Count > MaxQueriesInCookie)
            {
                existingQueries = existingQueries.Take(MaxQueriesInCookie).ToList();
            }

            var serializedData = JsonSerializer.Serialize(existingQueries);

            // Check if data fits in cookie
            if (System.Text.Encoding.UTF8.GetByteCount(serializedData) > MaxCookieSize)
            {
                // If too large, reduce number of queries until it fits
                for (int i = MaxQueriesInCookie - 1; i > 0; i--)
                {
                    existingQueries = existingQueries.Take(i).ToList();
                    serializedData = JsonSerializer.Serialize(existingQueries);
                    if (System.Text.Encoding.UTF8.GetByteCount(serializedData) <= MaxCookieSize)
                    {
                        break;
                    }
                }
            }

            var cookieOptions = new CookieOptions
            {
                Expires = DateTime.Now.AddDays(7),
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Lax,
                Secure = false // Set to true in production with HTTPS
            };

            httpContext.Response.Cookies.Append(CookieName, serializedData, cookieOptions);
        }
        catch (Exception)
        {
            // Silently fail cookie storage - don't break the application
        }
    }

    public IEnumerable<QueryLog> GetQueriesFromCookie()
    {
        try
        {
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext == null) return Enumerable.Empty<QueryLog>();

            var cookieData = httpContext.Request.Cookies[CookieName];
            if (string.IsNullOrEmpty(cookieData)) return Enumerable.Empty<QueryLog>();

            var queries = JsonSerializer.Deserialize<List<QueryLog>>(cookieData);
            return queries ?? Enumerable.Empty<QueryLog>();
        }
        catch (Exception)
        {
            return Enumerable.Empty<QueryLog>();
        }
    }

    public QueryLogStatistics GetStatisticsFromCookie()
    {
        try
        {
            var allLogs = GetQueriesFromCookie().ToList();

            if (!allLogs.Any())
            {
                return CreatePlaceholderStatistics();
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
        catch (Exception)
        {
            return CreatePlaceholderStatistics();
        }
    }

    public void ClearCookieData()
    {
        try
        {
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext == null) return;

            httpContext.Response.Cookies.Delete(CookieName);
        }
        catch (Exception)
        {
            // Silently fail
        }
    }

    public void AddPlaceholderData()
    {
        try
        {
            var placeholderQueries = CreatePlaceholderQueries();
            foreach (var query in placeholderQueries.Take(10)) // Add first 10 to cookie
            {
                StoreQueryInCookie(query);
            }
        }
        catch (Exception)
        {
            // Silently fail
        }
    }

    private QueryLogStatistics CreatePlaceholderStatistics()
    {
        return new QueryLogStatistics
        {
            TotalQueries = 25,
            AverageExecutionTimeMs = 45.5,
            TotalExecutionTimeMs = 1137,
            TotalAffectedRows = 1250,
            LastQueryAt = DateTime.Now.AddMinutes(-5),
            FirstQueryAt = DateTime.Now.AddHours(-2),
            QueriesByType = new Dictionary<string, int>
            {
                ["SELECT"] = 12,
                ["GROUP BY"] = 8,
                ["JOIN"] = 3,
                ["INSERT"] = 2
            },
            QueriesByTable = new Dictionary<string, int>
            {
                ["Exhibits"] = 15,
                ["Categories"] = 6,
                ["QueryLogs"] = 4
            },
            QueriesByGroupByField = new Dictionary<string, int>
            {
                ["Category"] = 5,
                ["Period"] = 3
            }
        };
    }

    private IEnumerable<QueryLog> CreatePlaceholderQueries()
    {
        var baseTime = DateTime.Now.AddHours(-2);
        var random = new Random();

        var queryTypes = new[] { "SELECT", "GROUP BY", "JOIN", "INSERT" };
        var tableNames = new[] { "Exhibits", "Categories", "QueryLogs" };
        var groupByFields = new[] { "Category", "Period", "" };
        var queryDescriptions = new[]
        {
            "Базовий SELECT запит: вибірка всіх експонатів",
            "GROUP BY: агрегація експонатів за категоріями",
            "JOIN операція: експонати з їх рейтингами та лайками",
            "SELECT з WHERE: фільтрація експонатів за категорією",
            "GROUP BY з HAVING: категорії з кількістю > 3",
            "Динамічний SQL-запит з множинними фільтрами",
            "Статистичні функції: COUNT, AVG, SUM, MIN, MAX"
        };

        for (int i = 0; i < 25; i++)
        {
            var queryType = queryTypes[random.Next(queryTypes.Length)];
            var tableName = tableNames[random.Next(tableNames.Length)];
            var groupByField = queryType == "GROUP BY" ? groupByFields[random.Next(groupByFields.Length - 1)] : "";
            var description = queryDescriptions[random.Next(queryDescriptions.Length)];

            // Create QueryLog with constructor - ExecutedAt will be set automatically by the constructor
            yield return new QueryLog(
                queryType,
                description,
                tableName,
                groupByField,
                random.Next(10, 200), // execution time
                random.Next(5, 100), // affected rows
                "Mozilla/5.0 (Browser Demo)",
                "127.0.0.1"
            );
        }
    }
}