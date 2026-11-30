using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Sistemas.Core.Data;
using Sistemas.Core.Domain;
using Sistemas.Core.Services;

namespace Sistemas.Tests;

public class RelojFijo(DateTimeOffset ahora) : TimeProvider
{
    public DateTimeOffset Ahora { get; set; } = ahora;
    public override DateTimeOffset GetUtcNow() => Ahora;
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}

public class UsuarioFijo : IUsuarioActual
{
    public string Nombre { get; set; } = "tecnico1";
}

/// <summary>Base SQLite en memoria creada con las migraciones reales (índices filtrados y CHECKs incluidos).</summary>
public sealed class Fixture : IDisposable
{
    private readonly SqliteConnection _conexion = new("DataSource=:memory:");
    public RelojFijo Reloj { get; } = new(new DateTimeOffset(2026, 11, 30, 10, 0, 0, TimeSpan.Zero));
    public UsuarioFijo Usuario { get; } = new();
    public DateOnly Hoy => Reloj.Hoy();
    public SistemasDbContext Db { get; }

    public Departamento Ventas { get; }
    public Departamento Recepcion { get; }
    public Empleado Ana { get; }
    public Empleado Luis { get; }

    public Fixture()
    {
        _conexion.Open();
        Db = NuevoContexto();
        Db.Database.Migrate(); // las mismas migraciones que se aplican en producción

        Ventas = new Departamento { Nombre = "Ventas" };
        Recepcion = new Departamento { Nombre = "Recepción" };
        Ana = new Empleado { NumeroEmpleado = "100", Nombre = "Ana", ApellidoPaterno = "López", Departamento = Ventas };
        Luis = new Empleado { NumeroEmpleado = "200", Nombre = "Luis", ApellidoPaterno = "Pérez", Departamento = Ventas };
        Db.AddRange(Ventas, Recepcion, Ana, Luis);
        Db.SaveChanges();
    }

    public SistemasDbContext NuevoContexto() =>
        new(new DbContextOptionsBuilder<SistemasDbContext>().UseSqlite(_conexion).Options, Usuario, Reloj);

    public AsignacionService Asignaciones => new(Db, Usuario, Reloj);
    public ActivoService Activos => new(Db, Usuario, Reloj);
    public LineaService Lineas => new(Db, Usuario, Reloj);
    public ConsultasService Consultas => new(Db, Reloj);

    public Task<Activo> CelularAsync(string tag, UsoActivo uso = UsoActivo.Asignacion) =>
        Activos.CrearAsync(new Activo { AssetTag = tag, TipoActivoId = 1, Marca = "Samsung", Modelo = "A15", Uso = uso });

    public Task<Activo> LaptopAsync(string tag, UsoActivo uso = UsoActivo.Asignacion, Departamento? propietario = null) =>
        Activos.CrearAsync(new Activo { AssetTag = tag, TipoActivoId = 10, Marca = "Dell", Modelo = "Latitude", Uso = uso, DepartamentoPropietarioId = propietario?.Id });

    public Task<LineaMovil> LineaAsync(string numero) =>
        Lineas.CrearAsync(new LineaMovil { Numero = numero, Operador = "Telcel" });

    public Task<Responsiva> ResguardoAsync(Empleado e, params ItemEntrega[] items) =>
        Asignaciones.AsignarAsync(new NuevaAsignacion(TipoAsignacion.Resguardo, e.Id, null, items, Hoy));

    public void Dispose()
    {
        Db.Dispose();
        _conexion.Dispose();
    }
}
