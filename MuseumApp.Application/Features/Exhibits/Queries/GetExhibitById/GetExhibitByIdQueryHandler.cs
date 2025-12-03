using MediatR;
using MuseumApp.Application.Abstractions;
using MuseumApp.Contracts.Exhibits;
using MuseumApp.Contracts.Exhibits.Queries;

namespace MuseumApp.Application.Features.Exhibits.Queries.GetExhibitById;

public class GetExhibitByIdQueryHandler : IRequestHandler<GetExhibitByIdQuery, ExhibitResponse>
{
    private readonly IExhibitRepository _exhibitRepository;

    public GetExhibitByIdQueryHandler(IExhibitRepository exhibitRepository)
    {
        _exhibitRepository = exhibitRepository;
    }

    public async Task<ExhibitResponse> Handle(GetExhibitByIdQuery request, CancellationToken cancellationToken)
    {
        var exhibit = await _exhibitRepository.GetByIdAsync(request.Id, cancellationToken);

        if (exhibit == null)
        {
            throw new KeyNotFoundException($"Exhibit with ID {request.Id} not found");
        }

        return new ExhibitResponse(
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
            exhibit.UpdatedAt);
    }
}