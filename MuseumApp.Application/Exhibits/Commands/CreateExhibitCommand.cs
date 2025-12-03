using MediatR;
using MuseumApp.Application.Abstractions;
using MuseumApp.Domain.Entity;

namespace MuseumApp.Application.Exhibits.Commands;

public class CreateExhibitCommand : IRequest<Unit>
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Period { get; set; } = string.Empty;
    public string Year { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public decimal? Price { get; set; }
    public bool Available { get; set; } = true;
        public decimal Rating { get; set; }
}

public class CreateExhibitCommandHandler : IRequestHandler<CreateExhibitCommand, Unit>
{
    private readonly IExhibitRepository _exhibitRepository;

    public CreateExhibitCommandHandler(IExhibitRepository exhibitRepository)
    {
        _exhibitRepository = exhibitRepository;
    }

    public async Task<Unit> Handle(CreateExhibitCommand request, CancellationToken cancellationToken)
    {
        var exhibit = new Exhibit(
            request.Title,
            request.Description,
            request.Period,
            request.Category,
            request.Year,
            request.Location,
            request.Rating,
            request.Available,
            request.Price,
            request.ImageUrl
        );

        await _exhibitRepository.CreateAsync(exhibit, cancellationToken);

        return Unit.Value;
    }
}