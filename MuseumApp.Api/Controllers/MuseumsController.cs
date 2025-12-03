using Microsoft.AspNetCore.Mvc;

namespace MuseumApp.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MuseumsController : ControllerBase
{
    private static readonly List<MuseumDto> Museums = new();

    [HttpGet]
    public ActionResult<IEnumerable<MuseumDto>> GetAll()
    {
        return Ok(Museums);
    }

    [HttpGet("{id}")]
    public ActionResult<MuseumDto> GetById(Guid id)
    {
        var museum = Museums.FirstOrDefault(m => m.Id == id);

        if (museum == null)
            return NotFound();

        return Ok(museum);
    }

    [HttpPost]
    public ActionResult<MuseumDto> Create([FromBody] CreateMuseumDto createMuseumDto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var museum = new MuseumDto
        {
            Id = Guid.NewGuid(),
            Name = createMuseumDto.Name,
            Description = createMuseumDto.Description,
            Address = createMuseumDto.Address,
            City = createMuseumDto.City,
            Country = createMuseumDto.Country,
            Phone = createMuseumDto.Phone,
            Email = createMuseumDto.Email,
            Website = createMuseumDto.Website,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        Museums.Add(museum);
        return CreatedAtAction(nameof(GetById), new { id = museum.Id }, museum);
    }
}

public class MuseumDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Website { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class CreateMuseumDto
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Country { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Website { get; set; }
}