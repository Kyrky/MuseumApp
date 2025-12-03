using Microsoft.EntityFrameworkCore;
using MuseumApp.Application.Abstractions;
using MuseumApp.Domain.Entity;
using MuseumApp.Infrastructure.Persistence;

namespace MuseumApp.Infrastructure.Repositories;

public class ExhibitRepository : IExhibitRepository
{
    private readonly AppDbContext _context;

    public ExhibitRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Exhibits.AnyAsync(e => e.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Exhibit>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _context.Exhibits
            .OrderBy(e => e.Title)
            .ToListAsync(cancellationToken);
    }

    public async Task<Exhibit?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Exhibits
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Exhibit>> SearchAsync(string searchText, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(searchText))
        {
            return new List<Exhibit>();
        }

        return await _context.Exhibits
            .Where(e => e.Title.Contains(searchText) ||
                       e.Description.Contains(searchText) ||
                       e.Period.Contains(searchText) ||
                       e.Category.Contains(searchText))
            .OrderBy(e => e.Title)
            .ToListAsync(cancellationToken);
    }

    public async Task CreateAsync(Exhibit exhibit, CancellationToken cancellationToken = default)
    {
        await _context.Exhibits.AddAsync(exhibit, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Exhibit exhibit, CancellationToken cancellationToken = default)
    {
        _context.Exhibits.Update(exhibit);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var exhibit = await GetByIdAsync(id, cancellationToken);
        if (exhibit != null)
        {
            _context.Exhibits.Remove(exhibit);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}