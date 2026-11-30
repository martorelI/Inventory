using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Sistemas.Core.Domain;
using Sistemas.Core.Services;

namespace Sistemas.Core.Data;

public class SistemasDbContext(
    DbContextOptions<SistemasDbContext> options,
    IUsuarioActual? usuario = null,
    TimeProvider? reloj = null)
    : IdentityDbContext<IdentityUser>(options)
{
    private readonly TimeProvider _reloj = reloj ?? TimeProvider.System;

    public DbSet<Departamento> Departamentos => Set<Departamento>();
    public DbSet<Empleado> Empleados => Set<Empleado>();
    public DbSet<TipoActivo> TiposActivo => Set<TipoActivo>();
    public DbSet<Activo> Activos => Set<Activo>();
    public DbSet<LineaMovil> LineasMoviles => Set<LineaMovil>();
    public DbSet<Asignacion> Asignaciones => Set<Asignacion>();
    public DbSet<Responsiva> Responsivas => Set<Responsiva>();
    public DbSet<Documento> Documentos => Set<Documento>();
    public DbSet<EventoBitacora> Eventos => Set<EventoBitacora>();

    /// <summary>Nombres de los índices que garantizan "una sola asignación activa". El servicio los usa para traducir el error.</summary>
    public const string IndiceActivoAsignado = "UX_Asignaciones_Activo_Activa";
    public const string IndiceLineaAsignada = "UX_Asignaciones_Linea_Activa";

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<Departamento>(e =>
        {
            e.Property(x => x.Nombre).HasMaxLength(100);
            e.HasIndex(x => x.Nombre).IsUnique();
        });

        b.Entity<Empleado>(e =>
        {
            e.Property(x => x.NumeroEmpleado).HasMaxLength(20);
            e.HasIndex(x => x.NumeroEmpleado).IsUnique();
            e.Property(x => x.Nombre).HasMaxLength(100);
            e.Property(x => x.ApellidoPaterno).HasMaxLength(100);
            e.Property(x => x.ApellidoMaterno).HasMaxLength(100);
            e.Property(x => x.Puesto).HasMaxLength(100);
            e.Property(x => x.CorreoLaboral).HasMaxLength(200);
            e.Property(x => x.CorreoPersonal).HasMaxLength(200);
            e.HasOne(x => x.Departamento).WithMany().OnDelete(DeleteBehavior.Restrict);
            e.Ignore(x => x.ApellidosNombres);
            e.Ignore(x => x.Etiqueta);
        });

        b.Entity<TipoActivo>(e =>
        {
            e.Property(x => x.Nombre).HasMaxLength(60);
            e.HasIndex(x => x.Nombre).IsUnique();
            e.HasData(TiposActivoIniciales);
        });

        b.Entity<Activo>(e =>
        {
            e.Property(x => x.AssetTag).HasMaxLength(30);
            e.HasIndex(x => x.AssetTag).IsUnique().HasFilter("[AssetTag] IS NOT NULL");
            e.Property(x => x.Serie).HasMaxLength(60);
            e.HasIndex(x => x.Serie).IsUnique().HasFilter("[Serie] IS NOT NULL");
            e.Property(x => x.Imei1).HasMaxLength(20);
            e.HasIndex(x => x.Imei1);
            e.Property(x => x.Imei2).HasMaxLength(20);
            e.Property(x => x.Marca).HasMaxLength(60);
            e.Property(x => x.Modelo).HasMaxLength(100);
            e.Property(x => x.IdentificadorModelo).HasMaxLength(60);
            e.Property(x => x.Especificaciones).HasMaxLength(500);
            e.Property(x => x.Ubicacion).HasMaxLength(100);
            e.Property(x => x.LoteAdquisicion).HasMaxLength(60);
            e.Property(x => x.Valor).HasPrecision(12, 2);
            e.Property(x => x.PorcentajeDepreciacionAnual).HasPrecision(5, 2);
            e.Property(x => x.AccesoriosOriginales).HasMaxLength(500);
            e.Property(x => x.MacAddress).HasMaxLength(17);
            e.Property(x => x.CuentaDispositivo).HasMaxLength(200);
            e.Property(x => x.BloqueoOperador).HasMaxLength(60);
            e.Property(x => x.NombreEquipo).HasMaxLength(63);
            e.Property(x => x.DireccionIp).HasMaxLength(45);
            e.Property(x => x.Cpu).HasMaxLength(100);
            e.Property(x => x.Origen).HasConversion<byte>();
            e.Property(x => x.PropietarioExterno).HasMaxLength(150);
            e.Property(x => x.NumeroPedimento).HasMaxLength(15);
            e.HasIndex(x => x.NumeroPedimento);
            e.Property(x => x.NumeroParte).HasMaxLength(60);
            e.Property(x => x.Uso).HasConversion<byte>();
            e.Property(x => x.Estado).HasConversion<byte>();
            e.HasOne(x => x.TipoActivo).WithMany().OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.DepartamentoPropietario).WithMany().OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t => t.HasCheckConstraint("CK_Activos_ExternoConPropietario",
                "[Origen] <> 2 OR [PropietarioExterno] IS NOT NULL"));
            e.Ignore(x => x.Descripcion);
            e.Ignore(x => x.EsExterno);
            e.Ignore(x => x.PedimentoConFormato);
            e.Ignore(x => x.Etiqueta);
        });

        b.Entity<LineaMovil>(e =>
        {
            e.ToTable("LineasMoviles");
            e.Property(x => x.Numero).HasMaxLength(15);
            e.HasIndex(x => x.Numero).IsUnique();
            e.Property(x => x.Operador).HasMaxLength(40);
            e.Property(x => x.Iccid).HasMaxLength(22);
            e.Property(x => x.PlanContratado).HasMaxLength(100);
            e.Property(x => x.RentaMensual).HasPrecision(10, 2);
            e.Property(x => x.NumeroCuenta).HasMaxLength(40);
            e.Property(x => x.NumeroContrato).HasMaxLength(40);
            e.Property(x => x.Estado).HasConversion<byte>();
            e.HasOne(x => x.DepartamentoPropietario).WithMany().OnDelete(DeleteBehavior.Restrict);
            e.Ignore(x => x.Etiqueta);
        });

        b.Entity<Asignacion>(e =>
        {
            e.ToTable("Asignaciones", t =>
            {
                t.HasCheckConstraint("CK_Asignaciones_UnArticulo",
                    "([ActivoId] IS NOT NULL AND [LineaMovilId] IS NULL) OR ([ActivoId] IS NULL AND [LineaMovilId] IS NOT NULL)");
                t.HasCheckConstraint("CK_Asignaciones_UnPoseedor",
                    "([EmpleadoId] IS NOT NULL AND [DepartamentoId] IS NULL) OR ([EmpleadoId] IS NULL AND [DepartamentoId] IS NOT NULL)");
                t.HasCheckConstraint("CK_Asignaciones_PrestamoConCompromiso",
                    "[Tipo] <> 2 OR [FechaCompromiso] IS NOT NULL");
                t.HasCheckConstraint("CK_Asignaciones_FechaDevolucion",
                    "[FechaDevolucion] IS NULL OR [FechaDevolucion] >= [FechaAsignacion]");
            });
            e.Property(x => x.Tipo).HasConversion<byte>();
            e.Property(x => x.AccesoriosEntregados).HasMaxLength(500);
            e.Property(x => x.AccesoriosDevueltos).HasMaxLength(500);
            e.Property(x => x.CondicionDevolucion).HasMaxLength(200);
            e.Property(x => x.AsignadoPor).HasMaxLength(100);
            e.Property(x => x.RecibidoPor).HasMaxLength(100);

            // El candado central: un activo / una línea no puede tener dos asignaciones sin devolver.
            e.HasIndex(x => x.ActivoId).IsUnique()
                .HasFilter("[ActivoId] IS NOT NULL AND [FechaDevolucion] IS NULL")
                .HasDatabaseName(IndiceActivoAsignado);
            e.HasIndex(x => x.LineaMovilId).IsUnique()
                .HasFilter("[LineaMovilId] IS NOT NULL AND [FechaDevolucion] IS NULL")
                .HasDatabaseName(IndiceLineaAsignada);
            // Historial (todas las asignaciones, activas o no).
            e.HasIndex(x => new { x.ActivoId, x.FechaAsignacion }).HasDatabaseName("IX_Asignaciones_Activo_Historial");
            e.HasIndex(x => new { x.LineaMovilId, x.FechaAsignacion }).HasDatabaseName("IX_Asignaciones_Linea_Historial");
            e.HasIndex(x => new { x.EmpleadoId, x.FechaDevolucion });
            e.HasIndex(x => new { x.DepartamentoId, x.FechaDevolucion });

            e.HasOne(x => x.Activo).WithMany(x => x.Asignaciones).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.LineaMovil).WithMany(x => x.Asignaciones).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Empleado).WithMany().OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Departamento).WithMany().OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ResponsivaEntrega).WithMany(x => x.AsignacionesEntregadas)
                .HasForeignKey(x => x.ResponsivaEntregaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ResponsivaDevolucion).WithMany(x => x.AsignacionesDevueltas)
                .HasForeignKey(x => x.ResponsivaDevolucionId).OnDelete(DeleteBehavior.Restrict);
            e.Ignore(x => x.EstaActiva);
            e.Ignore(x => x.Poseedor);
            e.Ignore(x => x.Articulo);
        });

        b.Entity<Responsiva>(e =>
        {
            e.HasIndex(x => x.Folio).IsUnique();
            e.Property(x => x.Tipo).HasConversion<byte>();
            e.Property(x => x.GeneradaPor).HasMaxLength(100);
            e.HasOne(x => x.Empleado).WithMany().OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Departamento).WithMany().OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.DocumentoFirmado).WithMany().OnDelete(DeleteBehavior.SetNull);
            e.Ignore(x => x.Articulos);
        });

        b.Entity<Documento>(e =>
        {
            e.Property(x => x.NombreArchivo).HasMaxLength(260);
            e.Property(x => x.ContentType).HasMaxLength(100);
            e.Property(x => x.SubidoPor).HasMaxLength(100);
        });

        b.Entity<EventoBitacora>(e =>
        {
            e.ToTable("Bitacora");
            e.Property(x => x.Tipo).HasConversion<byte>();
            e.Property(x => x.Detalle).HasMaxLength(2000);
            e.Property(x => x.Usuario).HasMaxLength(100);
            e.HasIndex(x => new { x.ActivoId, x.Fecha });
            e.HasIndex(x => new { x.LineaMovilId, x.Fecha });
            e.HasOne(x => x.Activo).WithMany(x => x.Eventos).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.LineaMovil).WithMany(x => x.Eventos).OnDelete(DeleteBehavior.Restrict);
        });

        foreach (var entidad in b.Model.GetEntityTypes().Where(t => typeof(IBuscable).IsAssignableFrom(t.ClrType)))
            b.Entity(entidad.ClrType).Property(nameof(IBuscable.TextoBusqueda)).HasMaxLength(1000);

        foreach (var entidad in b.Model.GetEntityTypes().Where(t => typeof(EntidadAuditada).IsAssignableFrom(t.ClrType)))
        {
            b.Entity(entidad.ClrType).Property(nameof(EntidadAuditada.CreadoPor)).HasMaxLength(100);
            b.Entity(entidad.ClrType).Property(nameof(EntidadAuditada.ModificadoPor)).HasMaxLength(100);
        }
    }

    /// <summary>Valores de las listas TipoEquipoMovil y TipoEquipo de FileMaker.</summary>
    public static readonly TipoActivo[] TiposActivoIniciales =
    [
        new() { Id = 1, Nombre = "Celular", Categoria = CategoriaActivo.Movil },
        new() { Id = 2, Nombre = "Tablet", Categoria = CategoriaActivo.Movil },
        new() { Id = 3, Nombre = "GPS", Categoria = CategoriaActivo.Movil },
        new() { Id = 10, Nombre = "Laptop", Categoria = CategoriaActivo.Computo },
        new() { Id = 11, Nombre = "Computadora", Categoria = CategoriaActivo.Computo },
        new() { Id = 12, Nombre = "Servidor", Categoria = CategoriaActivo.Computo },
        new() { Id = 20, Nombre = "Monitor", Categoria = CategoriaActivo.Periferico },
        new() { Id = 21, Nombre = "Teclado", Categoria = CategoriaActivo.Periferico },
        new() { Id = 22, Nombre = "Mouse", Categoria = CategoriaActivo.Periferico },
        new() { Id = 23, Nombre = "Cámara", Categoria = CategoriaActivo.Periferico },
        new() { Id = 24, Nombre = "Micrófono", Categoria = CategoriaActivo.Periferico },
        new() { Id = 25, Nombre = "Tablet de dibujo", Categoria = CategoriaActivo.Periferico },
        new() { Id = 26, Nombre = "Escáner de códigos", Categoria = CategoriaActivo.Periferico },
        new() { Id = 27, Nombre = "Impresora de etiquetas", Categoria = CategoriaActivo.Periferico },
        new() { Id = 40, Nombre = "Teléfono fijo", Categoria = CategoriaActivo.Otro },
        new() { Id = 41, Nombre = "Televisión", Categoria = CategoriaActivo.Otro },
        new() { Id = 42, Nombre = "Audio/Video", Categoria = CategoriaActivo.Otro },
        new() { Id = 43, Nombre = "Equipo de redes", Categoria = CategoriaActivo.Otro },
        new() { Id = 44, Nombre = "Checador", Categoria = CategoriaActivo.Otro },
        new() { Id = 45, Nombre = "Radio", Categoria = CategoriaActivo.Otro },
    ];

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        Auditar();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken ct = default)
    {
        Auditar();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, ct);
    }

    private void Auditar()
    {
        foreach (var entry in ChangeTracker.Entries<IBuscable>())
        {
            if (entry.State is EntityState.Added or EntityState.Modified)
                entry.Entity.TextoBusqueda = entry.Entity.ComponerTextoBusqueda();
        }

        var ahora = _reloj.GetLocalNow().DateTime;
        var quien = usuario?.Nombre ?? "sistema";
        foreach (var entry in ChangeTracker.Entries<EntidadAuditada>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreadoEn = ahora;
                entry.Entity.CreadoPor = quien;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.ModificadoEn = ahora;
                entry.Entity.ModificadoPor = quien;
            }
        }
    }
}
