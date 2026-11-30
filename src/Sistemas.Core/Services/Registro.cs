using Microsoft.Extensions.DependencyInjection;

namespace Sistemas.Core.Services;

public static class Registro
{
    public static IServiceCollection AddServiciosSistemas(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<AsignacionService>();
        services.AddScoped<ActivoService>();
        services.AddScoped<LineaService>();
        services.AddScoped<ConsultasService>();
        return services;
    }
}
