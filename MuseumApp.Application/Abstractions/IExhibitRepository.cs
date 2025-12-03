using MuseumApp.Domain.Entity;

namespace MuseumApp.Application.Abstractions;

public interface IExhibitRepository
{
    Task<Exhibit?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Exhibit>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Exhibit>> SearchAsync(string searchText, CancellationToken cancellationToken = default);
    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);
    Task CreateAsync(Exhibit exhibit, CancellationToken cancellationToken = default);
    Task UpdateAsync(Exhibit exhibit, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}