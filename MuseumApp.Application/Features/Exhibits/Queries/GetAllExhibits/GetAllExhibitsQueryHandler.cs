using MediatR;
using MuseumApp.Application.Abstractions;
using MuseumApp.Contracts.Exhibits;
using MuseumApp.Contracts.Exhibits.Queries;

namespace MuseumApp.Application.Features.Exhibits.Queries.GetAllExhibits;

public class GetAllExhibitsQueryHandler : IRequestHandler<GetAllExhibitsQuery, IReadOnlyList<ExhibitResponse>>
{
    private readonly IExhibitRepository _exhibitRepository;

    public GetAllExhibitsQueryHandler(IExhibitRepository exhibitRepository)
    {
        _exhibitRepository = exhibitRepository;
    }

    public async Task<IReadOnlyList<ExhibitResponse>> Handle(GetAllExhibitsQuery request, CancellationToken cancellationToken)
    {
        var exhibits = await _exhibitRepository.GetAllAsync(cancellationToken);

        return exhibits.Select(exhibit => new ExhibitResponse(
            exhibit.Id,
            exhibit.Title,
            exhibit.Description,
            exhibit.Period,
            exhibit.Category,
            exhibit.ImageUrl,
            exhibit.Year,
            exhibit.Location,
            exhibit.Available,
            exhibit.Price,
            exhibit.Rating,
            exhibit.CreatedAt,
            exhibit.UpdatedAt)).ToList();
    }
}