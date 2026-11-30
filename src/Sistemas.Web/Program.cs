using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Sistemas.Core.Data;
using Sistemas.Core.Services;
using Sistemas.Web.Infraestructura;
using System.Globalization;

var builder = WebApplication.CreateBuilder(args);

// ---- Base de datos ----
// Producción: SQL Server Express. "Sqlite" existe solo para probar la app sin instalar SQL Server.
var proveedor = builder.Configuration["Database:Provider"] ?? "SqlServer";
var cadena = builder.Configuration.GetConnectionString("Sistemas")
             ?? throw new InvalidOperationException("Falta ConnectionStrings:Sistemas en la configuración.");
builder.Services.AddDbContext<SistemasDbContext>(o =>
{
    if (proveedor.Equals("Sqlite", StringComparison.OrdinalIgnoreCase)) o.UseSqlite(cadena);
    else o.UseSqlServer(cadena, sql => sql.EnableRetryOnFailure());
});

// ---- Autenticación: cuentas locales (ASP.NET Core Identity) ----
// Para Active Directory más adelante: ver docs/02-diseno.md, sección "Autenticación".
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
builder.Services.AddServiciosSistemas();
builder.Services.Configure<OpcionesResponsiva>(builder.Configuration.GetSection("Responsiva"));

var cultura = new CultureInfo("es-MX");
CultureInfo.DefaultThreadCurrentCulture = cultura;
CultureInfo.DefaultThreadCurrentUICulture = cultura;

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets().AllowAnonymous();
app.MapRazorPages().WithStaticAssets();

await app.InicializarAsync();
app.Run();

public partial class Program;
