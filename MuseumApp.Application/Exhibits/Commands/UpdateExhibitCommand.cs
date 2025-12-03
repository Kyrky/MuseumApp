using MediatR;
using MuseumApp.Application.Abstractions;
using MuseumApp.Domain.Entity;

namespace MuseumApp.Application.Exhibits.Commands;

public class UpdateExhibitCommand : IRequest<Unit>
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Period { get; set; } = string.Empty;
    public string Year { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public decimal? Price { get; set; }
    public bool Available { get; set; }
          public decimal Rating { get; set; }
}

public class UpdateExhibitCommandHandler : IRequestHandler<UpdateExhibitCommand, Unit>
{
    private readonly IExhibitRepository _exhibitRepository;

    public UpdateExhibitCommandHandler(IExhibitRepository exhibitRepository)
    {
        _exhibitRepository = exhibitRepository;
    }

    public async Task<Unit> Handle(UpdateExhibitCommand request, CancellationToken cancellationToken)
    {
        var exhibit = await _exhibitRepository.GetByIdAsync(request.Id, cancellationToken);

        if (exhibit == null)
        {
            throw new Exception($"Exhibit with ID {request.Id} not found");
        }

        exhibit.UpdateDetails(
            request.Title,
            request.Description,
            request.Period,
            request.Category,
            request.Year,
            request.Location,
            request.Price,
            request.ImageUrl,
            request.Available,
            request.Rating
        );

        await _exhibitRepository.UpdateAsync(exhibit, cancellationToken);

        return Unit.Value;
    }
}