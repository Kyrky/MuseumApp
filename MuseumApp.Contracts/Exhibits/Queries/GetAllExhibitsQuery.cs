using MediatR;
using MuseumApp.Contracts.Exhibits;

namespace MuseumApp.Contracts.Exhibits.Queries;

public record GetAllExhibitsQuery() : IRequest<IReadOnlyList<ExhibitResponse>>;