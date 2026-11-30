using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Sistemas.Core.Data;
using Sistemas.Core.Services;
using Sistemas.Web.Infraestructura;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);

// ---- Carpeta de datos: base SQLite y llaves de la cookie de sesión ----
// En el servidor: /var/lib/sistemas (ver docs/03-despliegue-linux.md). En desarrollo: ./datos junto al proyecto.
var carpetaDatos = Path.GetFullPath(
    builder.Configuration["Datos:Carpeta"] is { Length: > 0 } c ? c : "datos",
    builder.Environment.ContentRootPath);
Directory.CreateDirectory(carpetaDatos);

var cadena = builder.Configuration.GetConnectionString("Sistemas")
             ?? $"Data Source={Path.Combine(carpetaDatos, "sistemas.db")}";
builder.Services.AddDbContext<SistemasDbContext>(o => o.UseSqlite(cadena));

// Sin esto las llaves viven en memoria y cada reinicio cierra la sesión de todos.
builder.Services.AddDataProtection()
    .SetApplicationName("Sistemas")
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(carpetaDatos, "llaves")));

// ---- Detrás de nginx ----
// nginx termina HTTPS y reenvía por HTTP a 127.0.0.1; estos encabezados le dicen a la app el esquema y la IP reales.
// Por omisión solo se aceptan si vienen de loopback, que es donde corre nginx.
builder.Services.Configure<ForwardedHeadersOptions>(o =>
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);

// ---- Autenticación: cuentas locales (ASP.NET Core Identity) ----
builder.Services
    .AddIdentity<IdentityUser, IdentityRole>(o =>
    {
        o.Password.RequiredLength = 10;
        o.Password.RequireNonAlphanumeric = false;
        o.Lockout.MaxFailedAccessAttempts = 5;
        o.User.RequireUniqueEmail = false;
    })
    .AddEntityFrameworkStores<SistemasDbContext>()
    .AddDefaultTokenProviders();
builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Cuenta/Login";
    o.LogoutPath = "/Cuenta/Logout";
    o.AccessDeniedPath = "/Cuenta/AccesoDenegado";
    o.ExpireTimeSpan = TimeSpan.FromHours(10);
    o.SlidingExpiration = true;
});
builder.Services.AddAuthorization(o =>
{
    // Todas las páginas requieren sesión salvo las marcadas con [AllowAnonymous].
    o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
});

builder.Services.AddRazorPages(o =>
{
    o.Conventions.AuthorizeFolder("/Usuarios", policy: "Admin");
    o.Conventions.AuthorizeFolder("/Catalogos", policy: "Admin");
})
// Las validaciones las hacen los servicios (mensajes en español); se evita el "required" implícito en inglés.
.AddMvcOptions(o => o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true);
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("Admin", p => p.RequireRole(Inicializacion.RolAdmin));

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUsuarioActual, UsuarioActualWeb>();
// Zona horaria de la empresa, no la del servidor (un VPS normalmente está en UTC).
builder.Services.AddServiciosSistemas(builder.Configuration["ZonaHoraria"]);
builder.Services.Configure<OpcionesResponsiva>(builder.Configuration.GetSection("Responsiva"));

var cultura = new CultureInfo("es-MX");
CultureInfo.DefaultThreadCurrentCulture = cultura;
CultureInfo.DefaultThreadCurrentUICulture = cultura;

var app = builder.Build();

// Publicada bajo una ruta de un sitio existente (p. ej. dominio.com/inventory): nginx reenvía la ruta completa
// y aquí se separa, así los enlaces, redirecciones y cookies quedan dentro de esa ruta.
if (app.Configuration["RutaBase"] is { Length: > 1 } rutaBase)
    app.UsePathBase("/" + rutaBase.Trim('/'));

app.UseForwardedHeaders();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}
// La redirección de HTTP a HTTPS la hace nginx.

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets().AllowAnonymous();
app.MapRazorPages().WithStaticAssets();

await app.InicializarAsync();
app.Run();

public partial class Program;
