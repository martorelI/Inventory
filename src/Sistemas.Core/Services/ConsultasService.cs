using Microsoft.EntityFrameworkCore;
using Sistemas.Core.Data;
using Sistemas.Core.Domain;

namespace Sistemas.Core.Services;

public record Resumen(
    int ActivosEnAlta,
    int ActivosEntregados,
    int PoolPrestamoDisponible,
    int PoolPrestamoTotal,
    int PrestamosVencidos,
    int LineasActivas,
    int LineasLibres,
    int LineasPlazoVencido,
    int Externos,
    int ExternosPorRetornar);

/// <summary>Consultas de solo lectura. Reemplazan los reportes y los campos calculados con VLookup de FileMaker.</summary>
public class ConsultasService(SistemasDbContext db, TimeProvider reloj)
{
    private IQueryable<Asignacion> AsignacionesConDetalle => db.Asignaciones.AsNoTracking()
        .Include(a => a.Activo).ThenInclude(x => x!.TipoActivo)
        .Include(a => a.LineaMovil)
        .Include(a => a.Empleado).ThenInclude(e => e!.Departamento)
        .Include(a => a.Departamento)
        .Include(a => a.ResponsivaEntrega)
        .Include(a => a.ResponsivaDevolucion);

    public IQueryable<Asignacion> AsignacionesActivas() =>
        AsignacionesConDetalle.Where(a => a.FechaDevolucion == null);

    /// <summary>Préstamos no devueltos cuya fecha compromiso ya pasó.</summary>
    public Task<List<Asignacion>> PrestamosVencidosAsync(CancellationToken ct = default)
    {
        var hoy = reloj.Hoy();
        return AsignacionesActivas()
            .Where(a => a.Tipo == TipoAsignacion.Prestamo && a.FechaCompromiso < hoy)
            .OrderBy(a => a.FechaCompromiso).ToListAsync(ct);
    }

    /// <summary>Historial completo de un equipo, más reciente primero.</summary>
    public Task<List<Asignacion>> HistorialActivoAsync(int activoId, CancellationToken ct = default) =>
        AsignacionesConDetalle.Where(a => a.ActivoId == activoId)
            .OrderByDescending(a => a.FechaAsignacion).ThenByDescending(a => a.Id).ToListAsync(ct);

    public Task<List<Asignacion>> HistorialLineaAsync(int lineaId, CancellationToken ct = default) =>
        AsignacionesConDetalle.Where(a => a.LineaMovilId == lineaId)
            .OrderByDescending(a => a.FechaAsignacion).ThenByDescending(a => a.Id).ToListAsync(ct);

    /// <summary>Todo lo que ha tenido un empleado (activo y devuelto). Útil para la baja del empleado.</summary>
    public Task<List<Asignacion>> HistorialEmpleadoAsync(int empleadoId, CancellationToken ct = default) =>
        AsignacionesConDetalle.Where(a => a.EmpleadoId == empleadoId)
            .OrderBy(a => a.FechaDevolucion != null).ThenByDescending(a => a.FechaAsignacion).ToListAsync(ct);

    public Task<List<Asignacion>> HistorialDepartamentoAsync(int departamentoId, CancellationToken ct = default) =>
        AsignacionesConDetalle.Where(a => a.DepartamentoId == departamentoId)
            .OrderBy(a => a.FechaDevolucion != null).ThenByDescending(a => a.FechaAsignacion).ToListAsync(ct);

    public Task<List<EventoBitacora>> BitacoraActivoAsync(int activoId, CancellationToken ct = default) =>
        db.Eventos.AsNoTracking().Where(e => e.ActivoId == activoId).OrderByDescending(e => e.Fecha).ThenByDescending(e => e.Id).ToListAsync(ct);

    public Task<List<EventoBitacora>> BitacoraLineaAsync(int lineaId, CancellationToken ct = default) =>
        db.Eventos.AsNoTracking().Where(e => e.LineaMovilId == lineaId).OrderByDescending(e => e.Fecha).ThenByDescending(e => e.Id).ToListAsync(ct);

    /// <summary>Equipos en alta sin asignación activa, opcionalmente solo de un uso.</summary>
    public IQueryable<Activo> ActivosDisponibles(UsoActivo? uso = null)
    {
        var q = db.Activos.AsNoTracking().Include(a => a.TipoActivo)
            .Where(a => a.Estado == EstadoActivo.Alta &&
                        !db.Asignaciones.Any(x => x.ActivoId == a.Id && x.FechaDevolucion == null));
        return uso is null ? q : q.Where(a => a.Uso == uso);
    }

    /// <summary>Líneas activas sin asignar (reporte ReporteLineasLibres).</summary>
    public IQueryable<LineaMovil> LineasLibres() =>
        db.LineasMoviles.AsNoTracking()
            .Where(l => l.Estado == EstadoLinea.Activa &&
                        !db.Asignaciones.Any(x => x.LineaMovilId == l.Id && x.FechaDevolucion == null));

    /// <summary>Líneas cuyo plazo forzoso ya terminó (reporte ReporteLineasVencidas, sin limitarlo a un operador).</summary>
    public IQueryable<LineaMovil> LineasPlazoVencido()
    {
        var hoy = reloj.Hoy();
        return db.LineasMoviles.AsNoTracking()
            .Where(l => l.Estado != EstadoLinea.Cancelada && l.FinPlazoForzoso < hoy);
    }

    /// <summary>Equipo externo (importación temporal) que sigue físicamente en la empresa.</summary>
    public IQueryable<Activo> ExternosEnPlanta() =>
        db.Activos.AsNoTracking().Where(a => a.Origen == OrigenActivo.Externo &&
                                             a.Estado != EstadoActivo.Retornado && a.Estado != EstadoActivo.Baja);

    public async Task<Resumen> ResumenAsync(CancellationToken ct = default)
    {
        var hoy = reloj.Hoy();
        var activosAlta = db.Activos.Where(a => a.Estado == EstadoActivo.Alta);
        var entregados = db.Asignaciones.Where(a => a.FechaDevolucion == null && a.ActivoId != null);
        return new Resumen(
            ActivosEnAlta: await activosAlta.CountAsync(ct),
            ActivosEntregados: await entregados.CountAsync(ct),
            PoolPrestamoDisponible: await ActivosDisponibles(UsoActivo.Prestamo).CountAsync(ct),
            PoolPrestamoTotal: await activosAlta.CountAsync(a => a.Uso == UsoActivo.Prestamo, ct),
            PrestamosVencidos: await db.Asignaciones.CountAsync(a =>
                a.FechaDevolucion == null && a.Tipo == TipoAsignacion.Prestamo && a.FechaCompromiso < hoy, ct),
            LineasActivas: await db.LineasMoviles.CountAsync(l => l.Estado == EstadoLinea.Activa, ct),
            LineasLibres: await LineasLibres().CountAsync(ct),
            LineasPlazoVencido: await LineasPlazoVencido().CountAsync(ct),
            Externos: await ExternosEnPlanta().CountAsync(ct),
            ExternosPorRetornar: await ExternosEnPlanta().CountAsync(a => a.FechaLimiteRetorno < hoy.AddDays(30), ct));
    }
}
