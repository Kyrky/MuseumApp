using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MuseumApp.Domain.Entity;
using MuseumApp.Infrastructure.Persistence;
using MuseumApp.Application.Attributes;
using MuseumApp.Api.Filters;

namespace MuseumApp.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[ServiceFilter(typeof(SqlQueryLoggingFilter))]
public class DatabaseDemoController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ILogger<DatabaseDemoController> _logger;

    public DatabaseDemoController(AppDbContext context, ILogger<DatabaseDemoController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // Демонстрація простих SELECT запитів
    [HttpGet("select-basic")]
    [LogSqlQuery("SELECT", "Базовий SELECT запит: вибірка всіх експонатів")]
    public async Task<IActionResult> SelectBasic()
    {
        var exhibits = await _context.Exhibits
            .Select(e => new { e.Id, e.Title, e.Category, e.Price })
            .ToListAsync();

        return Ok(new {
            Message = "Базовий SELECT запит виконано",
            Count = exhibits.Count,
            Data = exhibits.Take(5) // Повертаємо перші 5 записів
        });
    }

    // Демонстрація SELECT з WHERE умовою
    [HttpGet("select-where")]
    [LogSqlQuery("SELECT", "SELECT з WHERE: фільтрація експонатів за категорією")]
    public async Task<IActionResult> SelectWhere([FromQuery] string category = "Археологія")
    {
        var exhibits = await _context.Exhibits
            .Where(e => e.Category == category)
            .Select(e => new { e.Id, e.Title, e.Category, e.Price, e.Rating })
            .ToListAsync();

        return Ok(new {
            Message = $"SELECT з WHERE для категорії '{category}' виконано",
            Category = category,
            Count = exhibits.Count,
            Data = exhibits
        });
    }

    // Демонстрація GROUP BY агрегації
    [HttpGet("groupby-category")]
    [LogSqlQuery("GROUP BY", "GROUP BY: агрегація експонатів за категоріями", GroupByField = "Category")]
    public async Task<IActionResult> GroupByCategory()
    {
        var categoryStats = await _context.Exhibits
            .GroupBy(e => e.Category)
            .Select(g => new
            {
                Category = g.Key,
                Count = g.Count(),
                AveragePrice = g.Average(e => e.Price),
                MaxPrice = g.Max(e => e.Price),
                MinPrice = g.Min(e => e.Price),
                AverageRating = g.Average(e => e.Rating),
                AvailableCount = g.Count(e => e.Available)
            })
            .OrderByDescending(x => x.Count)
            .ToListAsync();

        return Ok(new {
            Message = "GROUP BY агрегація за категоріями виконана",
            Categories = categoryStats.Count,
            Data = categoryStats
        });
    }

    // Демонстрація множинної агрегації GROUP BY
    [HttpGet("groupby-period")]
    [LogSqlQuery("GROUP BY", "GROUP BY: агрегація експонатів за періодами", GroupByField = "Period")]
    public async Task<IActionResult> GroupByPeriod()
    {
        var periodStats = await _context.Exhibits
            .GroupBy(e => e.Period)
            .Select(g => new
            {
                Period = g.Key,
                Count = g.Count(),
                AverageRating = g.Average(e => e.Rating),
                AveragePrice = g.Average(e => e.Price),
                AvailablePercentage = Math.Round((double)g.Count(e => e.Available) / g.Count() * 100, 2)
            })
            .OrderByDescending(x => x.Count)
            .ToListAsync();

        return Ok(new {
            Message = "GROUP BY агрегація за періодами виконана",
            Periods = periodStats.Count,
            Data = periodStats
        });
    }

    // Демонстрація складного GROUP BY з HAVING
    [HttpGet("groupby-having")]
    [LogSqlQuery("GROUP BY", "GROUP BY з HAVING: категорії з кількістю > 3", GroupByField = "Category")]
    public async Task<IActionResult> GroupByHaving([FromQuery] int minCount = 3)
    {
        var filteredStats = await _context.Exhibits
            .GroupBy(e => e.Category)
            .Where(g => g.Count() >= minCount)
            .Select(g => new
            {
                Category = g.Key,
                Count = g.Count(),
                AverageRating = g.Average(e => e.Rating),
                TotalValue = g.Sum(e => e.Price)
            })
            .OrderByDescending(x => x.Count)
            .ToListAsync();

        return Ok(new {
            Message = $"GROUP BY з HAVING (min count = {minCount}) виконаний",
            FilteredCategories = filteredStats.Count,
            Data = filteredStats
        });
    }

    // Демонстрація JOIN операції
    [HttpGet("join-demo")]
    [LogSqlQuery("JOIN", "JOIN операція: експонати з їх рейтингами")]
    public async Task<IActionResult> JoinDemo()
    {
        var exhibitDetails = await _context.Exhibits
            .Where(e => e.Available)
            .Select(e => new
            {
                e.Id,
                e.Title,
                e.Category,
                e.Period,
                e.Price,
                e.Rating,
                Available = e.Available
            })
            .OrderByDescending(x => x.Rating)
            .Take(10)
            .ToListAsync();

        return Ok(new {
            Message = "JOIN операція виконана",
            Count = exhibitDetails.Count,
            Data = exhibitDetails
        });
    }

    // Демонстрація статистичних функцій
    [HttpGet("statistical-functions")]
    [LogSqlQuery("SELECT", "Статистичні функції: COUNT, AVG, SUM, MIN, MAX")]
    public async Task<IActionResult> StatisticalFunctions()
    {
        var statistics = await _context.Exhibits
            .Select(e => e.Price)
            .Where(p => p.HasValue && p.Value > 0)
            .ToListAsync();

        var priceStats = new
        {
            TotalExhibits = statistics.Count,
            AveragePrice = statistics.Any() ? statistics.Average(p => p.Value) : 0,
            TotalValue = statistics.Sum(p => p.Value),
            MinPrice = statistics.Any() ? statistics.Min(p => p.Value) : 0,
            MaxPrice = statistics.Any() ? statistics.Max(p => p.Value) : 0,
            MedianPrice = statistics.Any() ? statistics.OrderBy(p => p).Skip(statistics.Count / 2).FirstOrDefault().Value : 0
        };

        return Ok(new {
            Message = "Статистичні функції виконані",
            Data = priceStats
        });
    }

    // Демонстрація динамічних SQL-запитів
    [HttpGet("dynamic-queries")]
    [LogSqlQuery("SELECT", "Динамічний SQL-запит з множинними фільтрами")]
    public async Task<IActionResult> DynamicQueries(
        [FromQuery] string? category = null,
        [FromQuery] decimal? minPrice = null,
        [FromQuery] decimal? maxPrice = null,
        [FromQuery] bool? available = null)
    {
        var query = _context.Exhibits.AsQueryable();

        if (!string.IsNullOrEmpty(category))
            query = query.Where(e => e.Category.Contains(category));

        if (minPrice.HasValue)
            query = query.Where(e => e.Price >= minPrice.Value);

        if (maxPrice.HasValue)
            query = query.Where(e => e.Price <= maxPrice.Value);

        if (available.HasValue)
            query = query.Where(e => e.Available == available.Value);

        var results = await query
            .Select(e => new { e.Id, e.Title, e.Category, e.Price, e.Rating, e.Available })
            .Take(20)
            .ToListAsync();

        return Ok(new {
            Message = "Динамічний SQL-запит виконаний",
            Filters = new { Category = category, MinPrice = minPrice, MaxPrice = maxPrice, Available = available },
            Count = results.Count,
            Data = results
        });
    }
}