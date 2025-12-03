using MediatR;
using MuseumApp.Contracts.Exhibits;

namespace MuseumApp.Contracts.Exhibits.Queries;

public record GetExhibitByIdQuery(Guid Id) : IRequest<ExhibitResponse>;