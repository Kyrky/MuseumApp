using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MuseumApp.Domain.Entity;
using MuseumApp.Infrastructure.Persistence;
using MuseumApp.Api.Filters;
using MuseumApp.Application.Attributes;
using System.Linq;

namespace MuseumApp.Api.Controllers;

[Route("api/search")]
[ApiController]
[ServiceFilter(typeof(SqlQueryLoggingFilter))]
public class SearchController : ControllerBase
{
    private readonly AppDbContext _context;

    public SearchController(AppDbContext context)
    {
        _context = context;
    }

    private string GenerateSqlDescription(
        string? q, string? categories, string? periods, bool? available,
        decimal? minPrice, decimal? maxPrice, decimal? minRating, decimal? maxRating,
        string sortBy, string? sortOrder)
    {
        var conditions = new List<string>();

        if (!string.IsNullOrWhiteSpace(q))
            conditions.Add($"WHERE (Title LIKE '%{q}%' OR Description LIKE '%{q}%' OR Location LIKE '%{q}%' OR Year LIKE '%{q}%')");

        if (!string.IsNullOrWhiteSpace(categories))
            conditions.Add($"AND Category IN ('{string.Join("', '", categories.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(c => c.Trim()))}')");

        if (!string.IsNullOrWhiteSpace(periods))
            conditions.Add($"AND Period IN ('{string.Join("', '", periods.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(p => p.Trim()))}')");

        if (available.HasValue)
            conditions.Add($"AND Available = {available.Value}");

        if (minPrice.HasValue)
            conditions.Add($"AND Price >= {minPrice.Value}");

        if (maxPrice.HasValue)
            conditions.Add($"AND Price <= {maxPrice.Value}");

        if (minRating.HasValue)
            conditions.Add($"AND Rating >= {minRating.Value}");

        if (maxRating.HasValue)
            conditions.Add($"AND Rating <= {maxRating.Value}");

        var orderBy = (sortOrder?.ToLower() ?? "desc") == "asc" ? "ASC" : "DESC";
        var orderField = sortBy?.ToLower() switch
        {
            "title" => "Title",
            "rating" => "Rating",
            "price" => "Price",
            "category" => "Category",
            "period" => "Period",
            _ => "CreatedAt"
        };

        return $"SELECT * FROM Exhibits {string.Join(" ", conditions)} ORDER BY {orderField} {orderBy}";
    }

    // GET: /api/search/advanced
    [HttpGet("advanced")]
    [LogSqlQuery("SELECT", "Пошуковий запит з множинними WHERE фільтрами: Exhibits")]
    public async Task<IActionResult> AdvancedSearch(
        string? q = null, // текстовий запит
        string? categories = null, // категорії через кому
        string? periods = null, // періоди через кому
        bool? available = null,
        decimal? minPrice = null,
        decimal? maxPrice = null,
        decimal? minRating = null,
        decimal? maxRating = null,
        string? sortBy = "createdAt", // createdAt, title, rating, price
        string? sortOrder = "desc", // asc, desc
        int page = 1,
        int pageSize = 20)
    {
        var query = _context.Exhibits.AsQueryable();

        // Текстовий пошук по多个 полях
        if (!string.IsNullOrWhiteSpace(q))
        {
            query = query.Where(e =>
                e.Title.Contains(q) ||
                e.Description.Contains(q) ||
                e.Category.Contains(q) ||
                e.Period.Contains(q) ||
                e.Location.Contains(q) ||
                e.Year.Contains(q));
        }

        // Фільтр по категоріях (можна вказати кілька через кому)
        if (!string.IsNullOrWhiteSpace(categories))
        {
            var categoryList = categories.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(c => c.Trim())
                .ToArray();
            query = query.Where(e => categoryList.Contains(e.Category));
        }

        // Фільтр по періодах (можна вказати кілька через кому)
        if (!string.IsNullOrWhiteSpace(periods))
        {
            var periodList = periods.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(p => p.Trim())
                .ToArray();
            query = query.Where(e => periodList.Contains(e.Period));
        }

        // Числові фільтри
        if (available.HasValue)
            query = query.Where(e => e.Available == available.Value);

        if (minPrice.HasValue)
            query = query.Where(e => e.Price >= minPrice.Value);

        if (maxPrice.HasValue)
            query = query.Where(e => e.Price <= maxPrice.Value);

        if (minRating.HasValue)
            query = query.Where(e => e.Rating >= minRating.Value);

        if (maxRating.HasValue)
            query = query.Where(e => e.Rating <= maxRating.Value);

        // Сортування
        sortBy = sortBy?.ToLower() ?? "createdat";
        var isAscending = (sortOrder?.ToLower() ?? "desc") == "asc";

        query = sortBy switch
        {
            "title" => isAscending ? query.OrderBy(e => e.Title) : query.OrderByDescending(e => e.Title),
            "rating" => isAscending ? query.OrderBy(e => e.Rating) : query.OrderByDescending(e => e.Rating),
            "price" => isAscending ? query.OrderBy(e => e.Price) : query.OrderByDescending(e => e.Price),
            "category" => isAscending ? query.OrderBy(e => e.Category) : query.OrderByDescending(e => e.Category),
            "period" => isAscending ? query.OrderBy(e => e.Period) : query.OrderByDescending(e => e.Period),
            _ => isAscending ? query.OrderBy(e => e.CreatedAt) : query.OrderByDescending(e => e.CreatedAt)
        };

        // Пагінація
        var totalCount = await query.CountAsync();
        var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);

        var exhibits = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(e => new
            {
                e.Id,
                e.Title,
                e.Description,
                e.Category,
                e.Period,
                e.Year,
                e.Location,
                e.ImageUrl,
                e.Price,
                e.Rating,
                e.Available,
                e.CreatedAt,
                e.UpdatedAt
            })
            .ToListAsync();

        // Фасети для фільтрів
        var facets = new
        {
            Categories = await _context.Exhibits
                .GroupBy(e => e.Category)
                .Select(g => new { Category = g.Key, Count = g.Count() })
                .OrderByDescending(f => f.Count)
                .ToListAsync(),
            Periods = await _context.Exhibits
                .GroupBy(e => e.Period)
                .Select(g => new { Period = g.Key, Count = g.Count() })
                .OrderByDescending(f => f.Count)
                .ToListAsync(),
            PriceRange = new
            {
                Min = await _context.Exhibits.Where(e => e.Price.HasValue).MinAsync(e => e.Price.Value),
                Max = await _context.Exhibits.Where(e => e.Price.HasValue).MaxAsync(e => e.Price.Value)
            },
            RatingRange = new
            {
                Min = await _context.Exhibits.MinAsync(e => e.Rating),
                Max = await _context.Exhibits.MaxAsync(e => e.Rating)
            }
        };

        // Generate SQL query description for display
        var sqlDescription = GenerateSqlDescription(q, categories, periods, available,
            minPrice, maxPrice, minRating, maxRating,
            sortBy ?? "createdAt", sortOrder);

        return Ok(new
        {
            exhibits,
            pagination = new
            {
                currentPage = page,
                pageSize,
                totalCount,
                totalPages,
                hasNextPage = page < totalPages,
                hasPreviousPage = page > 1
            },
            facets,
            filters = new
            {
                q,
                categories,
                periods,
                available,
                minPrice,
                maxPrice,
                minRating,
                maxRating,
                sortBy,
                sortOrder
            },
            sqlQuery = new
            {
                command = "SELECT",
                description = "Пошуковий запит з множинними WHERE фільтрами: Exhibits",
                sqlText = sqlDescription,
                executedAt = DateTime.UtcNow,
                affectedRows = exhibits.Count
            }
        });
    }

    // GET: /api/search/suggestions
    [HttpGet("suggestions")]
    public async Task<IActionResult> GetSuggestions(string term, int limit = 10)
    {
        if (string.IsNullOrWhiteSpace(term) || term.Length < 2)
            return Ok(new { suggestions = new string[0] });

        term = term.ToLower();

        var suggestions = await _context.Exhibits
            .Where(e => e.Title.ToLower().Contains(term) ||
                       e.Description.ToLower().Contains(term) ||
                       e.Category.ToLower().Contains(term))
            .Select(e => e.Title)
            .Distinct()
            .Take(limit)
            .ToListAsync();

        return Ok(new { suggestions });
    }

    // GET: /api/search/quick
    [HttpGet("quick")]
    public async Task<IActionResult> QuickSearch(string term, int limit = 5)
    {
        if (string.IsNullOrWhiteSpace(term))
            return Ok(new { results = new object[0] });

        var exhibits = await _context.Exhibits
            .Where(e => e.Title.Contains(term) ||
                       e.Description.Contains(term) ||
                       e.Category.Contains(term))
            .OrderByDescending(e => e.CreatedAt)
            .Take(limit)
            .Select(e => new
            {
                e.Id,
                e.Title,
                e.Category,
                e.ImageUrl,
                e.Rating
            })
            .ToListAsync();

        return Ok(new { results = exhibits });
    }

    // GET: /api/search/stats
    [HttpGet("stats")]
    public async Task<IActionResult> GetSearchStats()
    {
        var stats = new
        {
            TotalExhibits = await _context.Exhibits.CountAsync(),
            TotalCategories = await _context.Exhibits.Select(e => e.Category).Distinct().CountAsync(),
            TotalPeriods = await _context.Exhibits.Select(e => e.Period).Distinct().CountAsync(),
            AvailableExhibits = await _context.Exhibits.CountAsync(e => e.Available),
            ExhibitsWithImages = await _context.Exhibits.CountAsync(e => !string.IsNullOrEmpty(e.ImageUrl)),
            ExhibitsWithPrices = await _context.Exhibits.CountAsync(e => e.Price.HasValue),
            AverageRating = await _context.Exhibits.AverageAsync(e => e.Rating),
            HighestRatedPeriod = await _context.Exhibits
                .GroupBy(e => e.Period)
                .Select(g => new { Period = g.Key, Rating = g.Average(e => e.Rating) })
                .OrderByDescending(g => g.Rating)
                .FirstOrDefaultAsync()
        };

        return Ok(stats);
    }
}