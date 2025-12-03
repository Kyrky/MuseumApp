using Microsoft.AspNetCore.Mvc;
using MuseumApp.Application.Services;
using Microsoft.AspNetCore.Authorization;

namespace MuseumApp.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SeedDataController : ControllerBase
{
    private readonly ICookieQueryStorageService _cookieStorage;

    public SeedDataController(ICookieQueryStorageService cookieStorage)
    {
        _cookieStorage = cookieStorage;
    }

    // GET: api/seeddata/add-placeholder
    [HttpGet("add-placeholder")]
    public IActionResult AddPlaceholderData()
    {
        try
        {
            _cookieStorage.AddPlaceholderData();
            return Ok(new {
                Message = "Placeholder data added successfully to cookies",
                Data = _cookieStorage.GetStatisticsFromCookie()
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { Error = ex.Message });
        }
    }

    // GET: api/seeddata/statistics
    [HttpGet("statistics")]
    public IActionResult GetCookieStatistics()
    {
        try
        {
            var stats = _cookieStorage.GetStatisticsFromCookie();
            return Ok(new {
                Message = "Cookie statistics retrieved successfully",
                Data = stats
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { Error = ex.Message });
        }
    }

    // DELETE: api/seeddata/clear
    [HttpDelete("clear")]
    public IActionResult ClearCookieData()
    {
        try
        {
            _cookieStorage.ClearCookieData();
            return Ok(new { Message = "Cookie data cleared successfully" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { Error = ex.Message });
        }
    }

    // GET: api/seeddata/queries
    [HttpGet("queries")]
    public IActionResult GetCookieQueries()
    {
        try
        {
            var queries = _cookieStorage.GetQueriesFromCookie();
            return Ok(new {
                Message = "Cookie queries retrieved successfully",
                Count = queries.Count(),
                Data = queries
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { Error = ex.Message });
        }
    }
}