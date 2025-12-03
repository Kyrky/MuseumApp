using Microsoft.AspNetCore.Mvc;
using MuseumApp.Application.Abstractions;
using MuseumApp.Application.Attributes;
using MuseumApp.Api.Filters;
using MuseumApp.Domain.Entity;

namespace MuseumApp.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
[ServiceFilter(typeof(SqlQueryLoggingFilter))]
public class ExhibitsApiController : ControllerBase
{
    private readonly IExhibitRepository _exhibitRepository;

    public ExhibitsApiController(IExhibitRepository exhibitRepository)
    {
        _exhibitRepository = exhibitRepository;
    }

    // DELETE: api/exhibitsapi/{id}
    [HttpDelete("{id:guid}")]
    [LogSqlQuery("DELETE", "Видалення експоната з таблиці Exhibits за ID")]
    public async Task<IActionResult> DeleteExhibit(Guid id)
    {
        try
        {
            // Перевіряємо, чи існує експонат
            var exhibit = await _exhibitRepository.GetByIdAsync(id);
            if (exhibit == null)
            {
                return NotFound(new { message = $"Експонат з ID {id} не знайдено" });
            }

            // Видаляємо експонат
            await _exhibitRepository.DeleteAsync(id);

            return Ok(new {
                message = "Експонат успішно видалено",
                deletedExhibitId = id,
                deletedExhibitTitle = exhibit.Title
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new {
                message = "Помилка при видаленні експоната",
                error = ex.Message
            });
        }
    }

    // GET: api/exhibitsapi/{id}
    [HttpGet("{id:guid}")]
    [LogSqlQuery("SELECT", "Отримання експоната з таблиці Exhibits за ID")]
    public async Task<IActionResult> GetExhibit(Guid id)
    {
        try
        {
            var exhibit = await _exhibitRepository.GetByIdAsync(id);
            if (exhibit == null)
            {
                return NotFound(new { message = $"Експонат з ID {id} не знайдено" });
            }

            return Ok(new
            {
                id = exhibit.Id,
                title = exhibit.Title,
                description = exhibit.Description,
                category = exhibit.Category,
                period = exhibit.Period,
                year = exhibit.Year,
                location = exhibit.Location,
                imageUrl = exhibit.ImageUrl,
                price = exhibit.Price,
                rating = exhibit.Rating,
                available = exhibit.Available,
                createdAt = exhibit.CreatedAt,
                updatedAt = exhibit.UpdatedAt
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new {
                message = "Помилка при отриманні експоната",
                error = ex.Message
            });
        }
    }
}