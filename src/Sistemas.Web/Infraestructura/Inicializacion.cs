using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Sistemas.Core.Data;

namespace Sistemas.Web.Infraestructura;

public static class Inicializacion
{
    public const string RolAdmin = "Admin";

    /// <summary>
    /// Crea/actualiza la base de datos (SQLite) y el primer usuario administrador.
    /// El administrador inicial solo se crea si no existe ningún usuario y si Inicial:AdminUsuario / Inicial:AdminPassword están configurados.
    /// </summary>
    public static async Task InicializarAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var sp = scope.ServiceProvider;
        var config = sp.GetRequiredService<IConfiguration>();
        var log = sp.GetRequiredService<ILogger<Program>>();
        var db = sp.GetRequiredService<SistemasDbContext>();

        // Crea la base si no existe y aplica las migraciones pendientes. Respalda antes de desplegar una versión nueva.
        if (config.GetValue("Database:AplicarMigraciones", true))
            await db.Database.MigrateAsync();
        // WAL: las lecturas no esperan a las escrituras. Queda guardado en el archivo de la base.
        await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;");

        var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
        if (!await roles.RoleExistsAsync(RolAdmin))
            await roles.CreateAsync(new IdentityRole(RolAdmin));

        var usuarios = sp.GetRequiredService<UserManager<IdentityUser>>();
        var nombre = config["Inicial:AdminUsuario"];
        var password = config["Inicial:AdminPassword"];
        if (!await usuarios.Users.AnyAsync() && !string.IsNullOrWhiteSpace(nombre) && !string.IsNullOrWhiteSpace(password))
        {
            var admin = new IdentityUser(nombre);
            var r = await usuarios.CreateAsync(admin, password);
            if (r.Succeeded)
            {
                await usuarios.AddToRoleAsync(admin, RolAdmin);
                log.LogWarning("Se creó el administrador inicial '{Usuario}'. Cambia su contraseña y quita Inicial:AdminPassword de la configuración.", nombre);
            }
            else
            {
                log.LogError("No se pudo crear el administrador inicial: {Errores}", string.Join("; ", r.Errors.Select(e => e.Description)));
            }
        }
    }
}
