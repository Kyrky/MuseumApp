using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MuseumApp.Application.Abstractions;
using MuseumApp.Application.Services;
using MuseumApp.Infrastructure.Persistence;
using MuseumApp.Infrastructure.Repositories;
using MuseumApp.Infrastructure.Services;

namespace MuseumApp.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseMySql(
                configuration.GetConnectionString("DefaultConnection"),
                new MySqlServerVersion(new Version(8, 0, 21))));

        services.AddScoped<IExhibitRepository, ExhibitRepository>();
        services.AddScoped<IQueryLoggerService, QueryLoggerService>();

        return services;
    }
}
