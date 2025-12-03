using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MuseumApp.Domain.Entity;
using MuseumApp.Infrastructure.Persistence;

namespace MuseumApp.Api.Controllers;

[Route("api/reports")]
[ApiController]
public class ReportsController : ControllerBase
{
    private readonly AppDbContext _context;

    public ReportsController(AppDbContext context)
    {
        _context = context;
    }

    // 1. Фільтрація за категорією
    [HttpGet("by-category")]
    public async Task<IActionResult> GetByCategory([FromQuery] string category)
    {
        var exhibits = await _context.Exhibits
            .Where(e => e.Category.Contains(category))
            .OrderBy(e => e.Title)
            .ToListAsync();

        return Ok(new
        {
            Category = category,
            Count = exhibits.Count,
            Exhibits = exhibits
        });
    }

    // 2. Фільтрація за періодом та агрегація ціни
    [HttpGet("by-period")]
    public async Task<IActionResult> GetByPeriod([FromQuery] string period)
    {
        var exhibits = await _context.Exhibits
            .Where(e => e.Period.Contains(period))
            .Select(e => new
            {
                e.Id,
                e.Title,
                e.Category,
                e.Period,
                e.Price,
                e.Rating,
                e.Available
            })
            .OrderByDescending(e => e.Price)
            .ToListAsync();

        var stats = new
        {
            Count = exhibits.Count,
            AveragePrice = exhibits.Where(e => e.Price.HasValue).Average(e => e.Price.Value),
            MaxPrice = exhibits.Where(e => e.Price.HasValue).Max(e => e.Price.Value),
            MinPrice = exhibits.Where(e => e.Price.HasValue).Min(e => e.Price.Value),
            TotalValue = exhibits.Where(e => e.Price.HasValue).Sum(e => e.Price.Value)
        };

        return Ok(new
        {
            Period = period,
            Stats = stats,
            Exhibits = exhibits
        });
    }

    // 3. Фільтрація за рейтингом
    [HttpGet("by-rating")]
    public async Task<IActionResult> GetByRating([FromQuery] decimal minRating = 0, [FromQuery] decimal maxRating = 5)
    {
        var exhibits = await _context.Exhibits
            .Where(e => e.Rating >= minRating && e.Rating <= maxRating)
            .OrderByDescending(e => e.Rating)
            .ToListAsync();

        var ratingGroups = exhibits
            .GroupBy(e => Math.Floor(e.Rating))
            .Select(g => new
            {
                Rating = g.Key,
                Count = g.Count(),
                AveragePrice = g.Where(e => e.Price.HasValue).Average(e => e.Price.Value)
            })
            .OrderByDescending(g => g.Rating)
            .ToList();

        return Ok(new
        {
            MinRating = minRating,
            MaxRating = maxRating,
            Count = exhibits.Count,
            RatingGroups = ratingGroups,
            Exhibits = exhibits
        });
    }

    // 4. Фільтрація за доступністю та ціною
    [HttpGet("by-availability")]
    public async Task<IActionResult> GetByAvailability([FromQuery] bool? available = null, [FromQuery] decimal? minPrice = null, [FromQuery] decimal? maxPrice = null)
    {
        var query = _context.Exhibits.AsQueryable();

        if (available.HasValue)
        {
            query = query.Where(e => e.Available == available.Value);
        }

        if (minPrice.HasValue)
        {
            query = query.Where(e => e.Price >= minPrice.Value);
        }

        if (maxPrice.HasValue)
        {
            query = query.Where(e => e.Price <= maxPrice.Value);
        }

        var exhibits = await query
            .OrderBy(e => e.Price)
            .ToListAsync();

        var stats = new
        {
            AvailableCount = exhibits.Count(e => e.Available),
            NotAvailableCount = exhibits.Count(e => !e.Available),
            WithPriceCount = exhibits.Count(e => e.Price.HasValue),
            AveragePrice = exhibits.Where(e => e.Price.HasValue).Average(e => e.Price.Value)
        };

        return Ok(new
        {
            Filters = new { Available = available, MinPrice = minPrice, MaxPrice = maxPrice },
            Stats = stats,
            Exhibits = exhibits
        });
    }

    // 5. Агрегація за категоріями з фільтрацією
    [HttpGet("category-aggregation")]
    public async Task<IActionResult> GetCategoryAggregation([FromQuery] string? searchTerm = null)
    {
        var query = _context.Exhibits.AsQueryable();

        if (!string.IsNullOrEmpty(searchTerm))
        {
            query = query.Where(e =>
                e.Title.Contains(searchTerm) ||
                e.Description.Contains(searchTerm) ||
                e.Category.Contains(searchTerm));
        }

        var categoryStats = await query
            .GroupBy(e => e.Category)
            .Select(g => new
            {
                Category = g.Key,
                Count = g.Count(),
                AverageRating = g.Average(e => e.Rating),
                AveragePrice = g.Where(e => e.Price.HasValue).Average(e => e.Price.Value),
                TotalValue = g.Where(e => e.Price.HasValue).Sum(e => e.Price.Value),
                AvailableCount = g.Count(e => e.Available),
                PriceRangeCount = g.Count(e => e.Price.HasValue)
            })
            .OrderByDescending(g => g.Count)
            .ToListAsync();

        var overallStats = new
        {
            TotalCategories = categoryStats.Count,
            TotalExhibits = categoryStats.Sum(g => g.Count),
            OverallAverageRating = categoryStats.Average(g => g.AverageRating),
            OverallTotalValue = categoryStats.Sum(g => g.TotalValue),
            OverallAvailableCount = categoryStats.Sum(g => g.AvailableCount)
        };

        return Ok(new
        {
            SearchTerm = searchTerm,
            OverallStats = overallStats,
            CategoryStatistics = categoryStats
        });
    }

    // Звіт по якісних показниках (рейтинг + доступність)
    [HttpGet("quality")]
    public async Task<IActionResult> GetQualityReport([FromQuery] int top = 10)
    {
        var exhibits = await _context.Exhibits
            .Where(e => e.Rating > 0 || e.Price.HasValue)
            .Select(e => new
            {
                e.Id,
                e.Title,
                e.Category,
                e.Rating,
                e.Price,
                e.Available,
                QualityScore = e.Rating * 10m + (e.Price.HasValue ? (e.Price.Value > 1000 ? 5m : e.Price.Value > 500 ? 3m : 1m) : 0m)
            })
            .OrderByDescending(e => e.QualityScore)
            .Take(top)
            .ToListAsync();

        return Ok(new
        {
            Top = top,
            Count = exhibits.Count,
            Exhibits = exhibits
        });
    }
}