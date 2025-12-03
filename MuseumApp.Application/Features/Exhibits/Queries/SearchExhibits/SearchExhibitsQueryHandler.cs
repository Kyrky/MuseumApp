using MediatR;
using MuseumApp.Application.Abstractions;
using MuseumApp.Contracts.Exhibits;
using MuseumApp.Contracts.Exhibits.Queries;

namespace MuseumApp.Application.Features.Exhibits.Queries.SearchExhibits;

public class SearchExhibitsQueryHandler : IRequestHandler<SearchExhibitsQuery, IReadOnlyList<ExhibitResponse>>
{
    private readonly IExhibitRepository _exhibitRepository;

    public SearchExhibitsQueryHandler(IExhibitRepository exhibitRepository)
    {
        _exhibitRepository = exhibitRepository;
    }

    public async Task<IReadOnlyList<ExhibitResponse>> Handle(SearchExhibitsQuery request, CancellationToken cancellationToken)
    {
        var exhibits = await _exhibitRepository.SearchAsync(request.SearchText, cancellationToken);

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