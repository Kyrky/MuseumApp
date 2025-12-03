using MediatR;
using Microsoft.AspNetCore.Mvc;
using MuseumApp.Contracts.Exhibits.Queries;
using MuseumApp.Infrastructure.Persistence;
using MuseumApp.Application.Attributes;
using MuseumApp.Api.Filters;

namespace MuseumApp.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[ServiceFilter(typeof(SqlQueryLoggingFilter))]
public class ExhibitsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly AppDbContext _context;

    public ExhibitsController(IMediator mediator, AppDbContext context)
    {
        _mediator = mediator;
        _context = context;
    }

    [HttpGet]
    [LogSqlQuery("SELECT", "Отримання всіх експонатів з таблиці Exhibits")]
    public async Task<IActionResult> GetAll()
    {
        var result = await _mediator.Send(new GetAllExhibitsQuery());
        return Ok(result);
    }

    [HttpGet("{id}")]
    [LogSqlQuery("SELECT", "Отримання експоната за ID з таблиці Exhibits")]
    public async Task<IActionResult> GetById(Guid id)
    {
        try
        {
            var result = await _mediator.Send(new GetExhibitByIdQuery(id));
            return Ok(result);
        }
        catch (KeyNotFoundException)
        {
            return NotFound($"Експонат з ID {id} не знайдено");
        }
    }

    [HttpGet("search")]
    [LogSqlQuery("SELECT", "Пошук експонатів за текстом з таблиці Exhibits")]
    public async Task<IActionResult> Search([FromQuery] string q)
    {
        if (string.IsNullOrWhiteSpace(q))
        {
            return BadRequest("Параметр пошуку 'q' є обов'язковим");
        }

        var result = await _mediator.Send(new SearchExhibitsQuery(q));
        return Ok(result);
    }

  }