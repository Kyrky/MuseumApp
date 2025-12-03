using MediatR;
using MuseumApp.Contracts.Exhibits;

namespace MuseumApp.Contracts.Exhibits.Queries;

public record SearchExhibitsQuery(string SearchText) : IRequest<IReadOnlyList<ExhibitResponse>>;