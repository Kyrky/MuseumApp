using MediatR;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;
using MuseumApp.Application.Services;

namespace MuseumApp.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMediatR(Assembly.GetExecutingAssembly());

        return services;
    }
}