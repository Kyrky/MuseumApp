using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MediatR;
using MuseumApp.Application.Exhibits.Commands;
using MuseumApp.Contracts.Exhibits.Queries;
using MuseumApp.Contracts.Exhibits;
using MuseumApp.Domain.Entity;
using MuseumApp.Infrastructure.Persistence;
using MuseumApp.Application.Abstractions;
using MuseumApp.Application.Attributes;
using MuseumApp.Api.Filters;

namespace MuseumApp.Api.Controllers;

[Route("admin")]
[ServiceFilter(typeof(SqlQueryLoggingFilter))]
public class AdminController : Controller
{
    private readonly IMediator _mediator;
    private readonly IExhibitRepository _exhibitRepository;
    private readonly AppDbContext _context;

    public AdminController(IMediator mediator, IExhibitRepository exhibitRepository, AppDbContext context)
    {
        _mediator = mediator;
        _exhibitRepository = exhibitRepository;
        _context = context;
    }

    // GET: /admin
    [HttpGet("")]
    public async Task<IActionResult> Index(
        string? searchText = null,
        string? category = null,
        string? period = null,
        bool? available = null,
        decimal? minPrice = null,
        decimal? maxPrice = null,
        decimal? minRating = null,
        decimal? maxRating = null)
    {
        var query = _context.Exhibits.AsQueryable();

        // Текстовий пошук
        if (!string.IsNullOrWhiteSpace(searchText))
        {
            query = query.Where(e =>
                e.Title.Contains(searchText) ||
                e.Description.Contains(searchText) ||
                e.Category.Contains(searchText) ||
                e.Period.Contains(searchText) ||
                e.Location.Contains(searchText));
        }

        // Фільтри
        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(e => e.Category.Contains(category));

        if (!string.IsNullOrWhiteSpace(period))
            query = query.Where(e => e.Period.Contains(period));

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

        var exhibits = await query
            .OrderByDescending(e => e.CreatedAt)
            .Select(e => new ExhibitResponse(
                e.Id,
                e.Title,
                e.Description,
                e.Period,
                e.Category,
                e.ImageUrl,
                e.Year,
                e.Location,
                e.Available,
                e.Price,
                e.Rating,
                e.CreatedAt,
                e.UpdatedAt
            ))
            .ToListAsync();

        // Передача параметрів фільтру у View для збереження стану
        ViewBag.SearchText = searchText;
        ViewBag.Category = category;
        ViewBag.Period = period;
        ViewBag.Available = available;
        ViewBag.MinPrice = minPrice;
        ViewBag.MaxPrice = maxPrice;
        ViewBag.MinRating = minRating;
        ViewBag.MaxRating = maxRating;

        // Отримання унікальних значень для фільтрів
        ViewBag.Categories = await _context.Exhibits
            .Select(e => e.Category)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync();

        ViewBag.Periods = await _context.Exhibits
            .Select(e => e.Period)
            .Distinct()
            .OrderBy(p => p)
            .ToListAsync();

        return View(exhibits);
    }

    // GET: /admin/create
    [HttpGet("create")]
    public IActionResult Create()
    {
        return View();
    }

    // POST: /admin/create
    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([FromForm] CreateExhibitCommand command)
    {
        if (ModelState.IsValid)
        {
            await _mediator.Send(command);
            return RedirectToAction(nameof(Index));
        }
        return View(command);
    }

    // GET: /admin/edit/{id}
    [HttpGet("edit/{id:guid}")]
    public async Task<IActionResult> Edit(Guid id)
    {
        var exhibit = await _exhibitRepository.GetByIdAsync(id);
        if (exhibit == null)
        {
            return NotFound();
        }

        var updateCommand = new UpdateExhibitCommand
        {
            Id = exhibit.Id,
            Title = exhibit.Title,
            Description = exhibit.Description,
            Category = exhibit.Category,
            Period = exhibit.Period,
            Year = exhibit.Year,
            Location = exhibit.Location,
            ImageUrl = exhibit.ImageUrl,
            Price = exhibit.Price,
            Available = exhibit.Available,
            Rating = exhibit.Rating
        };

        return View(updateCommand);
    }

    // POST: /admin/edit/{id}
    [HttpPost("edit/{id:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, [FromForm] UpdateExhibitCommand command)
    {
        if (id != command.Id)
        {
            return BadRequest();
        }

        if (ModelState.IsValid)
        {
            await _mediator.Send(command);
            return RedirectToAction(nameof(Index));
        }
        return View(command);
    }

    // POST: /admin/delete/{id}
    [HttpPost("delete/{id:guid}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _exhibitRepository.DeleteAsync(id);
        return RedirectToAction(nameof(Index));
    }

    // GET: /admin/reports
    [HttpGet("reports")]
    [LogSqlQuery("GROUP BY", "Агрегація даних з GROUP BY по категоріях та періодах з таблиці Exhibits")]
    public async Task<IActionResult> Reports()
    {
        try
        {
            // Отримуємо всі експонати для спрощення розрахунків
            var allExhibits = await _context.Exhibits.ToListAsync();

            // 🚀 ПРОКАЧАНА СТАТИСТИКА - СВОДНІ ТАБЛИЦІ (PIVOT TABLES)

            // 1. Матриця Категорія x Період (двовимірна зведена таблиця)
            var categoryPeriodMatrix = allExhibits
                .GroupBy(e => new { e.Category, e.Period })
                .Select(g => new
                {
                    Category = g.Key.Category,
                    Period = g.Key.Period,
                    Count = g.Count(),
                    AvgPrice = g.Any(e => e.Price.HasValue && e.Price > 0) ? g.Where(e => e.Price.HasValue && e.Price > 0).Average(e => e.Price.Value) : 0m,
                    AvgRating = Math.Round(g.Average(e => e.Rating), 2),
                    AvailableCount = g.Count(e => e.Available)
                })
                .OrderBy(x => x.Category)
                .ThenBy(x => x.Period)
                .ToList();

            // 2. Статистика по категоріях з розширеними метриками
            var categoryStats = allExhibits
                .GroupBy(e => e.Category)
                .Select(g => new
                {
                    Category = g.Key,
                    TotalExhibits = g.Count(),
                    AvailableExhibits = g.Count(e => e.Available),
                    AverageRating = Math.Round(g.Average(e => e.Rating), 2),
                    AveragePrice = g.Any(e => e.Price.HasValue && e.Price > 0) ? g.Where(e => e.Price.HasValue && e.Price > 0).Average(e => e.Price.Value) : 0m,
                    TotalValue = g.Where(e => e.Price.HasValue && e.Price > 0).Select(e => e.Price.Value).Sum(),
                    // 🆕 Нові метрики для курсової роботи
                    RatingStdDev = CalculateStdDev(g.Select(e => e.Rating)),
                    PriceRange = new
                    {
                        Min = g.Where(e => e.Price.HasValue && e.Price > 0).Min(e => e.Price.Value),
                        Max = g.Where(e => e.Price.HasValue && e.Price > 0).Max(e => e.Price.Value)
                    },
                    PeriodDiversity = g.Select(e => e.Period).Distinct().Count()
                })
                .OrderByDescending(g => g.TotalExhibits)
                .ToList();

            // 3. Статистика по періодах з тимчасовим аналізом
            var periodStats = allExhibits
                .GroupBy(e => e.Period)
                .Select(g => new
                {
                    Period = g.Key,
                    TotalExhibits = g.Count(),
                    AverageRating = Math.Round(g.Average(e => e.Rating), 2),
                    AveragePrice = g.Any(e => e.Price.HasValue && e.Price > 0) ? g.Where(e => e.Price.HasValue && e.Price > 0).Average(e => e.Price.Value) : 0m,
                    AvailableCount = g.Count(e => e.Available),
                    // 🆕 Нові метрики
                    TotalCategories = g.Select(e => e.Category).Distinct().Count(),
                    AverageYear = g.Any(e => int.TryParse(e.Year, out int year)) ? g.Where(e => int.TryParse(e.Year, out _)).Select(e => int.Parse(e.Year)).Average() : 0
                })
                .OrderByDescending(g => g.TotalExhibits)
                .ToList();

            // 4. 🆕 Рейтингова матриця (Категорія x Рейтингова група)
            var ratingMatrix = allExhibits
                .GroupBy(e => new {
                    Category = e.Category,
                    RatingGroup = GetRatingGroup(e.Rating)
                })
                .Select(g => new
                {
                    Category = g.Key.Category,
                    RatingGroup = g.Key.RatingGroup,
                    Count = g.Count(),
                    Percentage = Math.Round((decimal)g.Count() / allExhibits.Count * 100, 2),
                    AvgPrice = g.Any(e => e.Price.HasValue && e.Price > 0) ? g.Where(e => e.Price.HasValue && e.Price > 0).Average(e => e.Price.Value) : 0m
                })
                .OrderBy(x => x.Category)
                .ThenBy(x => x.RatingGroup)
                .ToList();

            // 5. 🆕 Цінова сегментація (цінові категорії)
            var priceSegments = allExhibits
                .Where(e => e.Price.HasValue && e.Price > 0)
                .GroupBy(e => GetPriceSegment(e.Price ?? 0))
                .Select(g => new
                {
                    PriceSegment = g.Key,
                    Count = g.Count(),
                    Percentage = Math.Round((decimal)g.Count() / allExhibits.Where(e => e.Price.HasValue && e.Price > 0).Count() * 100, 2),
                    TotalValue = g.Sum(e => e.Price ?? 0),
                    AverageRating = Math.Round(g.Average(e => e.Rating), 2),
                    Categories = g.Select(e => e.Category).Distinct().ToList()
                })
                .OrderBy(x => x.PriceSegment)
                .ToList();

            // 6. 🆕 Кореляційний аналіз (залежність рейтингу від інших параметрів)
            var correlationStats = allExhibits
                .GroupBy(e => e.Category)
                .Select(g => new
                {
                    Category = g.Key,
                    Count = g.Count(),
                    AvgRating = Math.Round(g.Average(e => e.Rating), 2),
                    AvgPrice = g.Any(e => e.Price.HasValue && e.Price > 0) ? g.Where(e => e.Price.HasValue && e.Price > 0).Average(e => e.Price.Value) : 0m,
                    RatingPriceCorrelation = CalculateCorrelation(
                        g.Where(e => e.Price.HasValue && e.Price > 0).Select(e => (double)e.Price.Value).ToList(),
                        g.Where(e => e.Price.HasValue && e.Price > 0).Select(e => (double)e.Rating).ToList()
                    ),
                    TopRatedExhibits = g.OrderByDescending(e => e.Rating).Take(3).Select(e => new { e.Title, e.Rating }).ToList()
                })
                .OrderByDescending(x => x.AvgRating)
                .ToList();

            // 7. 🆕 Динаміка створення експонатів (якщо є дані про час)
            var creationStats = allExhibits
                .Where(e => e.CreatedAt > DateTime.MinValue)
                .GroupBy(e => new {
                    Year = e.CreatedAt.Year,
                    Month = e.CreatedAt.Month
                })
                .Select(g => new
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    MonthName = System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(g.Key.Month),
                    Count = g.Count(),
                    Categories = g.Select(e => e.Category).Distinct().Count(),
                    AvgRating = Math.Round(g.Average(e => e.Rating), 2)
                })
                .OrderByDescending(x => x.Year)
                .ThenByDescending(x => x.Month)
                .ToList();

            // Топ експонатів за рейтингом
            var topExhibits = allExhibits
                .OrderByDescending(e => e.Rating)
                .Take(20)
                .Select(e => new
                {
                    e.Id,
                    e.Title,
                    e.Category,
                    e.Period,
                    e.Rating,
                    e.Price,
                    e.Available
                })
                .ToList();

            // Загальна статистика (прокачана)
            var overallStats = new
            {
                TotalExhibits = allExhibits.Count,
                AvailableExhibits = allExhibits.Count(e => e.Available),
                TotalCategories = allExhibits.Select(e => e.Category).Distinct().Count(),
                TotalPeriods = allExhibits.Select(e => e.Period).Distinct().Count(),
                AverageRating = Math.Round(allExhibits.Average(e => e.Rating), 2),
                TotalValue = allExhibits.Where(e => e.Price.HasValue && e.Price > 0).Select(e => e.Price.Value).Sum(),
                ExhibitsWithPrice = allExhibits.Count(e => e.Price.HasValue && e.Price > 0),
                AveragePrice = allExhibits.Any(e => e.Price.HasValue && e.Price > 0) ? allExhibits.Where(e => e.Price.HasValue && e.Price > 0).Average(e => e.Price.Value) : 0m,
                // 🆕 Нові агреговані показники
                RatingDistribution = new
                {
                    Excellent = allExhibits.Count(e => e.Rating >= 4.5m),
                    Good = allExhibits.Count(e => e.Rating >= 3.5m && e.Rating < 4.5m),
                    Average = allExhibits.Count(e => e.Rating >= 2.5m && e.Rating < 3.5m),
                    BelowAverage = allExhibits.Count(e => e.Rating >= 1.5m && e.Rating < 2.5m),
                    Poor = allExhibits.Count(e => e.Rating < 1.5m)
                }
            };

            // Розподіл рейтингів (прокачана версія)
            var ratingDistribution = new List<object>
            {
                new { RatingRange = "0-1", Count = allExhibits.Count(e => e.Rating >= 0 && e.Rating < 1), Percentage = Math.Round((decimal)allExhibits.Count(e => e.Rating >= 0 && e.Rating < 1) / allExhibits.Count * 100, 2) },
                new { RatingRange = "1-2", Count = allExhibits.Count(e => e.Rating >= 1 && e.Rating < 2), Percentage = Math.Round((decimal)allExhibits.Count(e => e.Rating >= 1 && e.Rating < 2) / allExhibits.Count * 100, 2) },
                new { RatingRange = "2-3", Count = allExhibits.Count(e => e.Rating >= 2 && e.Rating < 3), Percentage = Math.Round((decimal)allExhibits.Count(e => e.Rating >= 2 && e.Rating < 3) / allExhibits.Count * 100, 2) },
                new { RatingRange = "3-4", Count = allExhibits.Count(e => e.Rating >= 3 && e.Rating < 4), Percentage = Math.Round((decimal)allExhibits.Count(e => e.Rating >= 3 && e.Rating < 4) / allExhibits.Count * 100, 2) },
                new { RatingRange = "4-5", Count = allExhibits.Count(e => e.Rating >= 4 && e.Rating <= 5), Percentage = Math.Round((decimal)allExhibits.Count(e => e.Rating >= 4 && e.Rating <= 5) / allExhibits.Count * 100, 2) }
            };

            // Найцінніші експонати (прокачана версія)
            var mostValuableExhibits = allExhibits
                .Where(e => e.Price.HasValue && e.Price > 0)
                .OrderByDescending(e => e.Price)
                .Take(10)
                .Select(e => new
                {
                    e.Id,
                    e.Title,
                    e.Category,
                    e.Price,
                    e.Rating,
                    ValuePerRating = e.Rating > 0 ? Math.Round((double)(e.Price.Value / e.Rating), 2) : 0
                })
                .ToList();

            // 🆕 Додаткові ViewBag для нових звітів
            ViewBag.CategoryPeriodMatrix = categoryPeriodMatrix;
            ViewBag.RatingMatrix = ratingMatrix;
            ViewBag.PriceSegments = priceSegments;
            ViewBag.CorrelationStats = correlationStats;
            ViewBag.CreationStats = creationStats;

            ViewBag.CategoryStats = categoryStats;
            ViewBag.PeriodStats = periodStats;
            ViewBag.TopExhibits = topExhibits;
            ViewBag.OverallStats = overallStats;
            ViewBag.RatingDistribution = ratingDistribution;
            ViewBag.MostValuableExhibits = mostValuableExhibits;
        }
        catch (Exception ex)
        {
            // Логування помилки та повернення базових даних
            Console.WriteLine($"Error in Reports: {ex.Message}");
            Console.WriteLine($"Stack trace: {ex.StackTrace}");

            ViewBag.CategoryStats = new List<object>
            {
                new { Category = "Помилка завантаження", TotalExhibits = 0, AvailableExhibits = 0, AveragePrice = 0.0, AverageRating = 0.0, TotalValue = 0.0 }
            };

            ViewBag.PeriodStats = new List<object>
            {
                new { Period = "Помилка завантаження", TotalExhibits = 0, AverageRating = 0.0, AveragePrice = 0.0, AvailableCount = 0 }
            };

            ViewBag.TopExhibits = new List<object>
            {
                new { Id = Guid.Empty, Title = "Помилка завантаження", Category = "-", Period = "-", Rating = 0.0, Price = (decimal?)null, Available = false }
            };

            ViewBag.OverallStats = new
            {
                TotalExhibits = 0,
                AvailableExhibits = 0,
                TotalCategories = 0,
                TotalPeriods = 0,
                AverageRating = 0.0,
                TotalValue = 0.0,
                ExhibitsWithPrice = 0,
                AveragePrice = 0.0
            };

            ViewBag.RatingDistribution = new List<object>();
            ViewBag.MostValuableExhibits = new List<object>();
            ViewBag.CategoryPeriodMatrix = new List<object>();
            ViewBag.RatingMatrix = new List<object>();
            ViewBag.PriceSegments = new List<object>();
            ViewBag.CorrelationStats = new List<object>();
            ViewBag.CreationStats = new List<object>();
        }

        return View();
    }

    // GET: /admin/api/export-exhibits
    [HttpGet("api/export-exhibits")]
    public async Task<IActionResult> ExportExhibits(
        string format = "csv",
        string? searchText = null,
        string? category = null,
        string? period = null,
        bool? available = null)
    {
        var query = _context.Exhibits.AsQueryable();

        // Застосувати ті ж самі фільтри, що й в Index
        if (!string.IsNullOrWhiteSpace(searchText))
        {
            query = query.Where(e =>
                e.Title.Contains(searchText) ||
                e.Description.Contains(searchText) ||
                e.Category.Contains(searchText) ||
                e.Period.Contains(searchText) ||
                e.Location.Contains(searchText));
        }

        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(e => e.Category.Contains(category));

        if (!string.IsNullOrWhiteSpace(period))
            query = query.Where(e => e.Period.Contains(period));

        if (available.HasValue)
            query = query.Where(e => e.Available == available.Value);

        var exhibits = await query
            .OrderByDescending(e => e.CreatedAt)
            .ToListAsync();

        if (format.ToLower() == "csv")
        {
            var csv = "ID,Title,Description,Category,Period,Year,Location,Price,Rating,Available,CreatedAt\n";
            foreach (var exhibit in exhibits)
            {
                csv += $"{exhibit.Id}," +
                       $"\"{exhibit.Title.Replace("\"", "\"\"")}\"," +
                       $"\"{exhibit.Description.Replace("\"", "\"\"")}\"," +
                       $"\"{exhibit.Category}\"," +
                       $"\"{exhibit.Period}\"," +
                       $"\"{exhibit.Year}\"," +
                       $"\"{exhibit.Location}\"," +
                       $"{exhibit.Price}," +
                       $"{exhibit.Rating}," +
                       $"{exhibit.Available}," +
                       $"{exhibit.CreatedAt:yyyy-MM-dd HH:mm:ss}\n";
            }

            var bytes = System.Text.Encoding.UTF8.GetBytes(csv);
            return File(bytes, "text/csv", "exhibits_export.csv");
        }
        else if (format.ToLower() == "json")
        {
            return Json(exhibits);
        }

        return BadRequest("Unsupported format");
    }

    // GET: /admin/api/chart-data
    [HttpGet("api/chart-data")]
    public async Task<IActionResult> GetChartData()
    {
        try
        {
            // Загальна статистика
            var overallStats = new
            {
                TotalExhibits = await _context.Exhibits.CountAsync(),
                AvailableExhibits = await _context.Exhibits.CountAsync(e => e.Available),
                TotalCategories = await _context.Exhibits.Select(e => e.Category).Distinct().CountAsync(),
                TotalPeriods = await _context.Exhibits.Select(e => e.Period).Where(p => !string.IsNullOrEmpty(p)).Distinct().CountAsync(),
                AverageRating = await _context.Exhibits.Where(e => e.Rating > 0).AverageAsync(e => e.Rating),
                TotalValue = await _context.Exhibits.Where(e => e.Price.HasValue).SumAsync(e => e.Price ?? 0)
            };

            // Статистика по категоріях
            var categoryStats = await _context.Exhibits
                .GroupBy(e => e.Category)
                .Select(g => new
                {
                    Category = g.Key,
                    TotalExhibits = g.Count(),
                    AvailableExhibits = g.Count(e => e.Available),
                    AveragePrice = g.Where(e => e.Price.HasValue).Average(e => e.Price ?? 0),
                    AverageRating = g.Average(e => e.Rating),
                    TotalValue = g.Where(e => e.Price.HasValue).Sum(e => e.Price ?? 0),
                    MaxRating = g.Max(e => e.Rating),
                    MinRating = g.Min(e => e.Rating)
                })
                .OrderByDescending(g => g.TotalExhibits)
                .ToListAsync();

            // Топ експонатів
            var topExhibits = await _context.Exhibits
                .OrderByDescending(e => e.Rating)
                .Take(20)
                .Select(e => new
                {
                    e.Id,
                    e.Title,
                    e.Category,
                    e.Period,
                    e.Rating,
                    e.Price,
                    e.Location,
                    e.CreatedAt
                })
                .ToListAsync();

            // Статистика по періодах
            var periodStats = await _context.Exhibits
                .Where(e => !string.IsNullOrEmpty(e.Period))
                .GroupBy(e => e.Period)
                .Select(g => new
                {
                    Period = g.Key,
                    TotalExhibits = g.Count(),
                    AverageRating = g.Average(e => e.Rating),
                    AveragePrice = g.Where(e => e.Price.HasValue).Average(e => e.Price ?? 0)
                })
                .OrderByDescending(g => g.TotalExhibits)
                .ToListAsync();

            // Статистика доступності
            var availabilityStats = new
            {
                Available = await _context.Exhibits.CountAsync(e => e.Available),
                Unavailable = await _context.Exhibits.CountAsync(e => !e.Available),
                AvailablePercentage = overallStats.TotalExhibits > 0 ?
                    (double)overallStats.AvailableExhibits / overallStats.TotalExhibits * 100 : 0
            };

            // Розподіл за ціновими діапазонами
            var priceRanges = new
            {
                Free = await _context.Exhibits.CountAsync(e => !e.Price.HasValue || e.Price == 0),
                Budget = await _context.Exhibits.CountAsync(e => e.Price > 0 && e.Price < 200),
                Standard = await _context.Exhibits.CountAsync(e => e.Price >= 200 && e.Price < 1000),
                Premium = await _context.Exhibits.CountAsync(e => e.Price >= 1000 && e.Price < 5000),
                Luxury = await _context.Exhibits.CountAsync(e => e.Price >= 5000)
            };

            // Симульовані дані активності за останні 7 днів
            var activityData = Enumerable.Range(0, 7)
                .Select(i => {
                    var date = DateTime.Now.AddDays(-6 + i);
                    return new
                    {
                        Date = date.ToString("yyyy-MM-dd"),
                        DayOfWeek = date.DayOfWeek.ToString(),
                        Visitors = Random.Shared.Next(200, 600),
                        Searches = Random.Shared.Next(50, 250)
                    };
                })
                .ToList();

            var result = new
            {
                Overall = overallStats,
                Categories = categoryStats,
                Periods = periodStats,
                TopExhibits = topExhibits,
                Availability = availabilityStats,
                PriceRanges = priceRanges,
                Activity = activityData,
                LastUpdated = DateTime.Now
            };

            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = "Error retrieving chart data", message = ex.Message });
        }
    }

    // GET: /admin/sql-analytics
    [HttpGet("sql-analytics")]
    public IActionResult SqlAnalytics()
    {
        return View();
    }

    // 🆕 Допоміжні методи для розширеної статистики

    // Розрахунок стандартного відхилення
    private double CalculateStdDev(IEnumerable<decimal> values)
    {
        if (!values.Any()) return 0;

        var valuesList = values.ToList();
        var mean = valuesList.Average();
        var sumOfSquares = valuesList.Sum(x => Math.Pow((double)(x - mean), 2));
        return Math.Sqrt(sumOfSquares / valuesList.Count);
    }

    // Розрахунок кореляції між двома наборами даних
    private double CalculateCorrelation(List<double> x, List<double> y)
    {
        if (x.Count != y.Count || x.Count == 0) return 0;

        var meanX = x.Average();
        var meanY = y.Average();

        var numerator = 0.0;
        var sumXSquared = 0.0;
        var sumYSquared = 0.0;

        for (int i = 0; i < x.Count; i++)
        {
            var diffX = x[i] - meanX;
            var diffY = y[i] - meanY;
            numerator += diffX * diffY;
            sumXSquared += diffX * diffX;
            sumYSquared += diffY * diffY;
        }

        var denominator = Math.Sqrt(sumXSquared * sumYSquared);
        return denominator == 0 ? 0 : numerator / denominator;
    }

    // Групування рейтингів
    private string GetRatingGroup(decimal rating)
    {
        if (rating >= 4.5m) return "Високий (4.5-5.0)";
        if (rating >= 3.5m) return "Хороший (3.5-4.5)";
        if (rating >= 2.5m) return "Середній (2.5-3.5)";
        if (rating >= 1.5m) return "Низький (1.5-2.5)";
        return "Дуже низький (0-1.5)";
    }

    // Сегментація цін (6 блоков)
    private string GetPriceSegment(decimal price)
    {
        if (price < 50) return "Бюджетный (<$50)";
        if (price < 200) return "Эконом ($50-$200)";
        if (price < 500) return "Стандарт ($200-$500)";
        if (price < 2000) return "Премиум ($500-$2000)";
        if (price < 10000) return "Люкс ($2000-$10000)";
        return "Коллекционный (>$10000)";
    }
}