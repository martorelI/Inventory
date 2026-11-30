using Microsoft.Extensions.DependencyInjection;

namespace Sistemas.Core.Services;

public static class Registro
{
    /// <param name="zonaHoraria">Id IANA, p. ej. "America/Tijuana". Null = zona del servidor.</param>
    public static IServiceCollection AddServiciosSistemas(this IServiceCollection services, string? zonaHoraria = null)
    {
        services.AddSingleton<TimeProvider>(string.IsNullOrWhiteSpace(zonaHoraria)
            ? TimeProvider.System
            : new RelojEmpresa(TimeZoneInfo.FindSystemTimeZoneById(zonaHoraria)));
        services.AddScoped<AsignacionService>();
        services.AddScoped<ActivoService>();
        services.AddScoped<LineaService>();
        services.AddScoped<ConsultasService>();
        return services;
    }
}
