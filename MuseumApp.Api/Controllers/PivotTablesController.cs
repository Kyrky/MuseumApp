using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MuseumApp.Api.Filters;
using MuseumApp.Application.Attributes;
using MuseumApp.Infrastructure.Persistence;
using System.Text.Json;

namespace MuseumApp.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
[ServiceFilter(typeof(SqlQueryLoggingFilter))]
public class PivotTablesController : ControllerBase
{
    private readonly AppDbContext _context;

    public PivotTablesController(AppDbContext context)
    {
        _context = context;
    }

    // GET: /api/pivottables/category-period-matrix
    [HttpGet("category-period-matrix")]
    [LogSqlQuery("GROUP BY + JOIN", "Матрична зведена таблиця: Категорія x Період з множинними агрегаціями")]
    public async Task<IActionResult> GetCategoryPeriodMatrix()
    {
        try
        {
            // Складний SQL запит з GROUP BY для демонстрації курсового проекту (MySQL синтаксис)
            var sql = @"
                SELECT
                    Category,
                    Period,
                    COUNT(*) as TotalExhibits,
                    AVG(CASE WHEN Price > 0 THEN Price ELSE NULL END) as AvgPrice,
                    AVG(Rating) as AvgRating,
                    SUM(CASE WHEN Available = 1 THEN 1 ELSE 0 END) as AvailableCount,
                    MAX(Price) as MaxPrice,
                    MIN(CASE WHEN Price > 0 THEN Price ELSE NULL END) as MinPrice
                FROM Exhibits
                WHERE Category IS NOT NULL AND Category != ''
                  AND Period IS NOT NULL AND Period != ''
                GROUP BY Category, Period
                HAVING COUNT(*) > 0
                ORDER BY COUNT(*) DESC, Category, Period
                LIMIT 20";

            var matrix = await _context.Database.SqlQueryRaw<PivotMatrixResult>(sql).ToListAsync();

            // Відбір 6 найбільш значущих комбінацій категорія-період
            var topCombinations = matrix
                .OrderByDescending(x => x.TotalExhibits)
                .Take(6)
                .ToList();

            // Створення простої структури для фронтенду - тільки 6 блоків
            var pivotBlocks = topCombinations.Select(x => new
            {
                Category = x.Category,
                Period = x.Period,
                TotalExhibits = x.TotalExhibits,
                AvgPrice = Math.Round(x.AvgPrice ?? 0, 2),
                AvgRating = Math.Round(x.AvgRating ?? 0, 2),
                AvailableCount = x.AvailableCount,
                MaxPrice = x.MaxPrice,
                MinPrice = x.MinPrice,
                DisplayText = $"{x.Category} - {x.Period}",
                Rank = topCombinations.FindIndex(item => item.Category == x.Category && item.Period == x.Period) + 1
            }).ToList();

            return Ok(new
            {
                success = true,
                data = pivotBlocks, // Замінили стару матрицю на простий список 6 блоків
                sqlQuery = sql,
                metadata = new
                {
                    TotalCategories = pivotBlocks.Select(x => x.Category).Distinct().Count(),
                    TotalPeriods = pivotBlocks.Select(x => x.Period).Distinct().Count(),
                    TotalBlocks = 6,
                    GeneratedAt = DateTime.UtcNow
                }
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { success = false, error = ex.Message });
        }
    }

    // GET: /api/pivottables/rating-price-correlation
    [HttpGet("rating-price-correlation")]
    [LogSqlQuery("CORRELATION", "Кореляційний аналіз між рейтингом та ціною з GROUP BY і агрегаціями")]
    public async Task<IActionResult> GetRatingPriceCorrelation()
    {
        try
        {
            // Демонстрація складних SQL операцій з кореляцією (MySQL синтаксис)
            var sql = @"
                SELECT
                    Category,
                    COUNT(*) as SampleSize,
                    AVG(Rating) as AvgRating,
                    AVG(CASE WHEN Price > 0 THEN Price ELSE NULL END) as AvgPrice,
                    STDDEV_SAMP(Rating) as RatingStdDev,
                    STDDEV_SAMP(CASE WHEN Price > 0 THEN Price ELSE NULL END) as PriceStdDev,
                    COUNT(CASE WHEN Rating >= 4.0 THEN 1 END) as HighRatedCount,
                    COUNT(CASE WHEN Rating >= 4.0 AND Price > 1000 THEN 1 END) as PremiumHighRatedCount,
                    MAX(Rating) as MaxRating,
                    MIN(CASE WHEN Price > 0 THEN Price ELSE NULL END) as MinPrice
                FROM Exhibits
                GROUP BY Category
                HAVING COUNT(*) >= 2
                ORDER BY AvgRating DESC";

            var correlations = await _context.Database.SqlQueryRaw<CorrelationResult>(sql).ToListAsync();

            // Розрахунок коефіцієнтів кореляції
            var correlationData = correlations.Select(c => new
            {
                Category = c.Category,
                SampleSize = c.SampleSize,
                AvgRating = Math.Round(c.AvgRating ?? 0, 2),
                AvgPrice = Math.Round(c.AvgPrice ?? 0, 2),
                AvgViews = Math.Round(c.AvgViews ?? 0, 2),
                RatingStdDev = Math.Round(c.RatingStdDev ?? 0, 2),
                PriceStdDev = Math.Round(c.PriceStdDev ?? 0, 2),
                HighRatedPercentage = c.SampleSize > 0 ? Math.Round((double)c.HighRatedCount / c.SampleSize * 100, 2) : 0,
                PremiumHighRatedPercentage = c.SampleSize > 0 ? Math.Round((double)c.PremiumHighRatedCount / c.SampleSize * 100, 2) : 0,
                RatingDistribution = new
                {
                    Max = c.MaxRating,
                    Spread = c.RatingStdDev ?? 0
                },
                PriceAccessibility = new
                {
                    MinPrice = c.MinPrice,
                    AvgPrice = Math.Round(c.AvgPrice ?? 0, 2)
                }
            }).ToList();

            return Ok(new
            {
                success = true,
                data = correlationData,
                sqlQuery = sql,
                analysis = new
                {
                    TotalCategories = correlationData.Count,
                    BestRatedCategory = correlationData.OrderByDescending(x => x.AvgRating).FirstOrDefault()?.Category,
                    MostExpensiveCategory = correlationData.OrderByDescending(x => x.AvgPrice).FirstOrDefault()?.Category,
                    MostViewedCategory = correlationData.OrderByDescending(x => x.AvgViews).FirstOrDefault()?.Category
                }
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { success = false, error = ex.Message });
        }
    }

    // GET: /api/pivottables/time-series-analysis
    [HttpGet("time-series-analysis")]
    [LogSqlQuery("TIME SERIES", "Часовий аналіз з DATE_TRUNC, GROUP BY і вікновими функціями")]
    public async Task<IActionResult> GetTimeSeriesAnalysis()
    {
        try
        {
            // Складний запит з часовими функціями для курсової роботи (MySQL синтаксис)
            var sql = @"
                SELECT
                    YEAR(CreatedAt) as Year,
                    MONTH(CreatedAt) as Month,
                    MONTHNAME(CreatedAt) as MonthName,
                    COUNT(*) as ExhibitsCreated,
                    COUNT(DISTINCT Category) as UniqueCategories,
                    AVG(Rating) as AvgRating,
                    AVG(CASE WHEN Price > 0 THEN Price ELSE NULL END) as AvgPrice,
                    COUNT(CASE WHEN Available = 1 THEN 1 END) as AvailableCount
                FROM Exhibits
                WHERE CreatedAt > '2020-01-01'
                GROUP BY YEAR(CreatedAt), MONTH(CreatedAt), MONTHNAME(CreatedAt)
                ORDER BY Year DESC, Month DESC";

            var timeSeries = await _context.Database.SqlQueryRaw<TimeSeriesResult>(sql).ToListAsync();

            var analysisData = timeSeries.Select(t => new
            {
                Period = $"{t.MonthName} {t.Year}",
                Year = t.Year,
                Month = t.Month,
                Metrics = new
                {
                    ExhibitsCreated = t.ExhibitsCreated,
                    UniqueCategories = t.UniqueCategories,
                    AvgRating = Math.Round(t.AvgRating ?? 0, 2),
                                        AvgPrice = Math.Round(t.AvgPrice ?? 0, 2),
                    AvailableCount = t.AvailableCount
                }
            }).ToList();

            return Ok(new
            {
                success = true,
                data = analysisData,
                sqlQuery = sql,
                summary = new
                {
                    TotalPeriods = analysisData.Count,
                    MostActiveMonth = analysisData.OrderByDescending(x => x.Metrics.ExhibitsCreated).FirstOrDefault()?.Period,
                    BestRatedPeriod = analysisData.OrderByDescending(x => x.Metrics.AvgRating).FirstOrDefault()?.Period,
                    Trends = CalculateTrends(timeSeries)
                }
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { success = false, error = ex.Message });
        }
    }

    // GET: /api/pivottables/advanced-analytics
    [HttpGet("advanced-analytics")]
    [LogSqlQuery("ADVANCED ANALYTICS", "Комплексний аналіз з CTE, підзапитами та множинними JOIN")]
    public async Task<IActionResult> GetAdvancedAnalytics()
    {
        try
        {
            // Демонстрація складних SQL концепцій для курсової роботи (MySQL синтаксис)
            var sql = @"
                SELECT
                    cs.Category,
                    cs.TotalExhibits,
                    cs.AvgRating,
                    cs.AvgPrice,
                                        IFNULL(hre.HighRatedCount, 0) as HighRatedCount,
                    IFNULL(ve.ValuableCount, 0) as ValuableCount,
                    IFNULL(ve.TotalValue, 0) as TotalValuableValue,
                    CASE
                        WHEN cs.TotalExhibits > 0
                        THEN (IFNULL(hre.HighRatedCount, 0) / cs.TotalExhibits * 100)
                        ELSE 0
                    END as HighRatedPercentage
                FROM (
                    SELECT
                        Category,
                        COUNT(*) as TotalExhibits,
                        AVG(Rating) as AvgRating,
                        AVG(CASE WHEN Price > 0 THEN Price ELSE NULL END) as AvgPrice
                    FROM Exhibits
                    GROUP BY Category
                ) cs
                LEFT JOIN (
                    SELECT Category, COUNT(*) as HighRatedCount
                    FROM Exhibits
                    WHERE Rating >= 4.0
                    GROUP BY Category
                ) hre ON cs.Category = hre.Category
                LEFT JOIN (
                    SELECT Category, COUNT(*) as ValuableCount, SUM(Price) as TotalValue
                    FROM Exhibits
                    WHERE Price > 1000
                    GROUP BY Category
                ) ve ON cs.Category = ve.Category
                ORDER BY cs.AvgRating DESC";

            var advancedData = await _context.Database.SqlQueryRaw<AdvancedAnalyticsResult>(sql).ToListAsync();

            var processedData = advancedData.Select(a => new
            {
                a.Category,
                Statistics = new
                {
                    TotalExhibits = a.TotalExhibits,
                    AvgRating = Math.Round(a.AvgRating ?? 0, 2),
                    AvgPrice = Math.Round(a.AvgPrice ?? 0, 2),
                                    },
                QualityMetrics = new
                {
                    HighRatedCount = a.HighRatedCount,
                    HighRatedPercentage = Math.Round(a.HighRatedPercentage, 2)
                },
                ValueMetrics = new
                {
                    ValuableCount = a.ValuableCount,
                    TotalValuableValue = Math.Round(a.TotalValuableValue ?? 0, 2),
                    AvgValuablePrice = a.ValuableCount > 0 ? Math.Round((a.TotalValuableValue ?? 0) / a.ValuableCount, 2) : 0
                }
            }).ToList();

            // Розрахунок RANK() вручну для MySQL
            var sortedData = processedData.OrderByDescending(x => x.Statistics.AvgRating).ToList();
            for (int i = 0; i < sortedData.Count; i++)
            {
                var current = sortedData[i];
                var ratingRank = i + 1;

                // Додаємо ранги в об'єкт
                var currentObj = (dynamic)current;
                currentObj.QualityMetrics.RatingRank = ratingRank;
            }

            // Сортируем по общему количеству экспонатов вместо просмотров
            var sortedByPopularity = processedData.OrderByDescending(x => x.Statistics.TotalExhibits).ToList();
            for (int i = 0; i < sortedByPopularity.Count; i++)
            {
                var current = sortedByPopularity[i];
                var popularityRank = i + 1;

                // Додаємо ранги популярності
                var currentObj = (dynamic)current;
                currentObj.QualityMetrics.PopularityRank = popularityRank;
            }

            return Ok(new
            {
                success = true,
                data = processedData,
                sqlQuery = sql,
                insights = new
                {
                    TopRatedCategory = sortedData.FirstOrDefault()?.Category,
                    MostPopularCategory = sortedByPopularity.FirstOrDefault()?.Category,
                    HighestQualityPercentage = processedData.Max(x => (double)((dynamic)x).QualityMetrics.HighRatedPercentage),
                    TotalValuableCategories = processedData.Count(x => ((dynamic)x).ValueMetrics.ValuableCount > 0)
                }
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { success = false, error = ex.Message });
        }
    }

    // Допоміжні методи

    private object CalculateTrends(List<TimeSeriesResult> timeSeries)
    {
        if (timeSeries.Count < 2) return null;

        var ordered = timeSeries.OrderByDescending(x => x.Year).ThenBy(x => x.Month).ToList();
        var latest = ordered.First();
        var previous = ordered.Skip(1).FirstOrDefault();

        if (previous == null) return null;

        return new
        {
            ExhibitsGrowth = previous.ExhibitsCreated > 0 ?
                Math.Round((double)(latest.ExhibitsCreated - previous.ExhibitsCreated) / previous.ExhibitsCreated * 100, 2) : 0,
            RatingChange = (latest.AvgRating ?? 0) - (previous.AvgRating ?? 0)
        };
    }
}

// Моделі для результатів SQL запитів
public class PivotMatrixResult
{
    public string Category { get; set; } = string.Empty;
    public string Period { get; set; } = string.Empty;
    public int TotalExhibits { get; set; }
    public decimal? AvgPrice { get; set; }
    public decimal? AvgRating { get; set; }
    public int AvailableCount { get; set; }
    public decimal? MaxPrice { get; set; }
    public decimal? MinPrice { get; set; }
}

public class CorrelationResult
{
    public string Category { get; set; } = string.Empty;
    public int SampleSize { get; set; }
    public decimal? AvgRating { get; set; }
    public decimal? AvgPrice { get; set; }
    public decimal? AvgViews { get; set; }
    public decimal? RatingStdDev { get; set; }
    public decimal? PriceStdDev { get; set; }
    public int HighRatedCount { get; set; }
    public int PremiumHighRatedCount { get; set; }
    public decimal? MaxRating { get; set; }
    public decimal? MinPrice { get; set; }
}

public class TimeSeriesResult
{
    public int Year { get; set; }
    public int Month { get; set; }
    public string MonthName { get; set; } = string.Empty;
    public int ExhibitsCreated { get; set; }
    public int UniqueCategories { get; set; }
    public decimal? AvgRating { get; set; }
        public decimal? AvgPrice { get; set; }
    public int AvailableCount { get; set; }
}

public class AdvancedAnalyticsResult
{
    public string Category { get; set; } = string.Empty;
    public int TotalExhibits { get; set; }
    public decimal? AvgRating { get; set; }
    public decimal? AvgPrice { get; set; }
        public int HighRatedCount { get; set; }
    public int ValuableCount { get; set; }
    public decimal? TotalValuableValue { get; set; }
    public double HighRatedPercentage { get; set; }
}