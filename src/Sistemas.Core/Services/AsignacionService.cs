using Microsoft.EntityFrameworkCore;
using Sistemas.Core.Data;
using Sistemas.Core.Domain;

namespace Sistemas.Core.Services;

/// <summary>Un artículo a entregar: un activo o una línea, nunca ambos.</summary>
public record ItemEntrega(int? ActivoId, int? LineaMovilId, string? Accesorios = null)
{
    public static ItemEntrega DeActivo(int id, string? accesorios = null) => new(id, null, accesorios);
    public static ItemEntrega DeLinea(int id) => new(null, id);
}

public record NuevaAsignacion(
    TipoAsignacion Tipo,
    int? EmpleadoId,
    int? DepartamentoId,
    IReadOnlyList<ItemEntrega> Items,
    DateOnly FechaAsignacion,
    DateOnly? FechaCompromiso = null,
    string? Observaciones = null);

/// <summary>Un artículo que se recibe de vuelta. Si Accesorios es null se asume que regresó con lo mismo que se entregó.</summary>
public record ItemDevolucion(int AsignacionId, string? AccesoriosDevueltos = null, string? Condicion = null);

public record NuevaDevolucion(
    IReadOnlyList<ItemDevolucion> Items,
    DateOnly FechaDevolucion,
    string? Observaciones = null);

/// <summary>
/// Reglas de asignación y devolución. Reemplaza los scripts AceptarAsignacion / EditarAsignacion /
/// AceptarDevolucion / EditarDevolucion de FileMaker y agrega las validaciones que allí faltaban.
/// </summary>
public class AsignacionService(SistemasDbContext db, IUsuarioActual usuario, TimeProvider reloj)
{
    public async Task<Responsiva> AsignarAsync(NuevaAsignacion cmd, CancellationToken ct = default)
    {
        var errores = new List<string>();
        var hoy = reloj.Hoy();

        // ---- Poseedor ----
        Empleado? empleado = null;
        Departamento? departamento = null;
        if ((cmd.EmpleadoId is null) == (cmd.DepartamentoId is null))
        {
            errores.Add("Indica a quién se entrega: a un empleado o a un departamento (solo uno).");
        }
        else if (cmd.EmpleadoId is { } empleadoId)
        {
            empleado = await db.Empleados.FindAsync([empleadoId], ct);
            if (empleado is null) errores.Add("El empleado no existe.");
            else if (!empleado.Activo) errores.Add($"{empleado.Etiqueta} está dado de baja; no se le pueden asignar equipos.");
        }
        else
        {
            departamento = await db.Departamentos.FindAsync([cmd.DepartamentoId!.Value], ct);
            if (departamento is null) errores.Add("El departamento no existe.");
            else if (!departamento.Activo) errores.Add($"El departamento {departamento.Nombre} está inactivo.");
        }

        // ---- Fechas ----
        if (cmd.FechaAsignacion > hoy)
            errores.Add("La fecha de asignación no puede ser futura.");
        DateOnly? compromiso = null;
        if (cmd.Tipo == TipoAsignacion.Prestamo)
        {
            if (cmd.FechaCompromiso is null)
                errores.Add("Un préstamo requiere fecha compromiso de devolución.");
            else if (cmd.FechaCompromiso < cmd.FechaAsignacion)
                errores.Add("La fecha compromiso no puede ser anterior a la fecha de asignación.");
            compromiso = cmd.FechaCompromiso;
        }

        // ---- Artículos ----
        if (cmd.Items.Count == 0)
            errores.Add("Selecciona al menos un equipo o una línea.");
        if (cmd.Items.Any(i => (i.ActivoId is null) == (i.LineaMovilId is null)))
            errores.Add("Cada artículo debe ser un equipo o una línea.");

        var activoIds = cmd.Items.Where(i => i.ActivoId is not null).Select(i => i.ActivoId!.Value).ToList();
        var lineaIds = cmd.Items.Where(i => i.LineaMovilId is not null).Select(i => i.LineaMovilId!.Value).ToList();
        if (activoIds.Distinct().Count() != activoIds.Count || lineaIds.Distinct().Count() != lineaIds.Count)
            errores.Add("Hay artículos repetidos.");

        var activos = await db.Activos.Include(a => a.TipoActivo)
            .Where(a => activoIds.Contains(a.Id)).ToDictionaryAsync(a => a.Id, ct);
        var lineas = await db.LineasMoviles
            .Where(l => lineaIds.Contains(l.Id)).ToDictionaryAsync(l => l.Id, ct);
        var ocupados = await db.Asignaciones
            .Where(x => x.FechaDevolucion == null &&
                        ((x.ActivoId != null && activoIds.Contains(x.ActivoId.Value)) ||
                         (x.LineaMovilId != null && lineaIds.Contains(x.LineaMovilId.Value))))
            .Include(x => x.Empleado).Include(x => x.Departamento).Include(x => x.ResponsivaEntrega)
            .ToListAsync(ct);

        foreach (var id in activoIds.Distinct())
        {
            if (!activos.TryGetValue(id, out var a)) { errores.Add($"El equipo #{id} no existe."); continue; }
            if (a.Estado != EstadoActivo.Alta)
                errores.Add($"{a.Etiqueta} está en estado {a.Estado} y no se puede asignar.");
            if (ocupados.FirstOrDefault(x => x.ActivoId == id) is { } o)
                errores.Add($"{a.Etiqueta} ya está asignado a {o.Poseedor} (folio {o.ResponsivaEntrega!.Folio}). Regístralo como devuelto primero.");
            if (a.Uso == UsoActivo.Prestamo && cmd.Tipo != TipoAsignacion.Prestamo)
                errores.Add($"{a.Etiqueta} es de préstamo temporal: solo puede entregarse como préstamo con fecha compromiso.");
        }
        foreach (var id in lineaIds.Distinct())
        {
            if (!lineas.TryGetValue(id, out var l)) { errores.Add($"La línea #{id} no existe."); continue; }
            if (l.Estado != EstadoLinea.Activa)
                errores.Add($"La línea {l.Numero} está {l.Estado.ToString().ToLowerInvariant()} y no se puede asignar.");
            if (ocupados.FirstOrDefault(x => x.LineaMovilId == id) is { } o)
                errores.Add($"La línea {l.Numero} ya está asignada a {o.Poseedor}. Regístrala como devuelta primero.");
        }

        if (errores.Count > 0) throw new ReglaNegocioException(errores);

        // ---- Registrar ----
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var responsiva = new Responsiva
        {
            Folio = await SiguienteFolioAsync(ct),
            Tipo = TipoResponsiva.Entrega,
            Fecha = cmd.FechaAsignacion,
            EmpleadoId = empleado?.Id,
            DepartamentoId = departamento?.Id,
            GeneradaPor = usuario.Nombre,
            Observaciones = Texto.Limpio(cmd.Observaciones),
        };
        db.Responsivas.Add(responsiva);

        var poseedor = empleado?.Etiqueta ?? $"Depto. {departamento!.Nombre}";
        var detalleTipo = cmd.Tipo == TipoAsignacion.Prestamo ? $"Préstamo hasta {compromiso:dd/MM/yyyy}" : "Resguardo";
        foreach (var item in cmd.Items)
        {
            var asignacion = new Asignacion
            {
                Tipo = cmd.Tipo,
                ActivoId = item.ActivoId,
                LineaMovilId = item.LineaMovilId,
                EmpleadoId = empleado?.Id,
                DepartamentoId = departamento?.Id,
                ResponsivaEntrega = responsiva,
                FechaAsignacion = cmd.FechaAsignacion,
                FechaCompromiso = compromiso,
                AccesoriosEntregados = Texto.Limpio(item.Accesorios),
                ObservacionesEntrega = Texto.Limpio(cmd.Observaciones),
                AsignadoPor = usuario.Nombre,
            };
            db.Asignaciones.Add(asignacion);
            db.Eventos.Add(new EventoBitacora
            {
                ActivoId = item.ActivoId,
                LineaMovilId = item.LineaMovilId,
                Fecha = reloj.GetLocalNow().DateTime,
                Tipo = TipoEvento.Asignacion,
                Detalle = $"{detalleTipo} a {poseedor}. Folio {responsiva.Folio}.",
                Usuario = usuario.Nombre,
            });
        }

        await GuardarAsync(ct);
        await tx.CommitAsync(ct);
        return responsiva;
    }

    public async Task<Responsiva> DevolverAsync(NuevaDevolucion cmd, CancellationToken ct = default)
    {
        var errores = new List<string>();
        var hoy = reloj.Hoy();

        if (cmd.Items.Count == 0) throw new ReglaNegocioException("Selecciona al menos un artículo a devolver.");
        if (cmd.FechaDevolucion > hoy) errores.Add("La fecha de devolución no puede ser futura.");

        var ids = cmd.Items.Select(i => i.AsignacionId).ToList();
        var asignaciones = await db.Asignaciones
            .Include(x => x.Activo).Include(x => x.LineaMovil)
            .Include(x => x.Empleado).Include(x => x.Departamento)
            .Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);

        foreach (var id in ids.Distinct())
        {
            if (!asignaciones.TryGetValue(id, out var a)) { errores.Add($"La asignación #{id} no existe."); continue; }
            if (!a.EstaActiva) errores.Add($"{a.Articulo} ya fue devuelto el {a.FechaDevolucion:dd/MM/yyyy}.");
            if (cmd.FechaDevolucion < a.FechaAsignacion)
                errores.Add($"{a.Articulo}: la fecha de devolución es anterior a la asignación ({a.FechaAsignacion:dd/MM/yyyy}).");
        }
        var poseedores = asignaciones.Values.Select(a => (a.EmpleadoId, a.DepartamentoId)).Distinct().ToList();
        if (poseedores.Count > 1)
            errores.Add("Una devolución solo puede incluir artículos del mismo empleado o departamento (es una sola carta).");

        if (errores.Count > 0) throw new ReglaNegocioException(errores);

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var primera = asignaciones.Values.First();
        var responsiva = new Responsiva
        {
            Folio = await SiguienteFolioAsync(ct),
            Tipo = TipoResponsiva.Devolucion,
            Fecha = cmd.FechaDevolucion,
            EmpleadoId = primera.EmpleadoId,
            DepartamentoId = primera.DepartamentoId,
            GeneradaPor = usuario.Nombre,
            Observaciones = Texto.Limpio(cmd.Observaciones),
        };
        db.Responsivas.Add(responsiva);

        foreach (var item in cmd.Items)
        {
            var a = asignaciones[item.AsignacionId];
            a.FechaDevolucion = cmd.FechaDevolucion;
            a.ResponsivaDevolucion = responsiva;
            // Igual que EditarDevolucion en FileMaker: por defecto regresa con los mismos accesorios.
            a.AccesoriosDevueltos = Texto.Limpio(item.AccesoriosDevueltos) ?? a.AccesoriosEntregados;
            a.CondicionDevolucion = Texto.Limpio(item.Condicion);
            a.ObservacionesDevolucion = Texto.Limpio(cmd.Observaciones);
            a.RecibidoPor = usuario.Nombre;

            var detalle = $"Devuelto por {a.Poseedor}. Folio {responsiva.Folio}.";
            if (a.CondicionDevolucion is not null) detalle += $" Condición: {a.CondicionDevolucion}.";
            if (a.Tipo == TipoAsignacion.Prestamo && a.FechaCompromiso is { } compromiso && cmd.FechaDevolucion > compromiso)
                detalle += $" Regresó con {cmd.FechaDevolucion.DayNumber - compromiso.DayNumber} día(s) de retraso.";
            db.Eventos.Add(new EventoBitacora
            {
                ActivoId = a.ActivoId,
                LineaMovilId = a.LineaMovilId,
                AsignacionId = a.Id,
                Fecha = reloj.GetLocalNow().DateTime,
                Tipo = TipoEvento.Devolucion,
                Detalle = detalle,
                Usuario = usuario.Nombre,
            });
        }

        await GuardarAsync(ct);
        await tx.CommitAsync(ct);
        return responsiva;
    }

    /// <summary>Extiende la fecha compromiso de un préstamo activo.</summary>
    public async Task ExtenderPrestamoAsync(int asignacionId, DateOnly nuevaFecha, CancellationToken ct = default)
    {
        var a = await db.Asignaciones.Include(x => x.Activo).Include(x => x.LineaMovil)
            .FirstOrDefaultAsync(x => x.Id == asignacionId, ct)
            ?? throw new ReglaNegocioException("La asignación no existe.");
        if (!a.EstaActiva || a.Tipo != TipoAsignacion.Prestamo)
            throw new ReglaNegocioException("Solo se puede extender un préstamo que no ha sido devuelto.");
        if (nuevaFecha < a.FechaAsignacion)
            throw new ReglaNegocioException("La fecha compromiso no puede ser anterior a la asignación.");

        var anterior = a.FechaCompromiso;
        a.FechaCompromiso = nuevaFecha;
        db.Eventos.Add(new EventoBitacora
        {
            ActivoId = a.ActivoId, LineaMovilId = a.LineaMovilId, AsignacionId = a.Id,
            Fecha = reloj.GetLocalNow().DateTime, Tipo = TipoEvento.Cambio, Usuario = usuario.Nombre,
            Detalle = $"Fecha compromiso del préstamo cambiada de {anterior:dd/MM/yyyy} a {nuevaFecha:dd/MM/yyyy}.",
        });
        await db.SaveChangesAsync(ct);
    }

    private async Task<int> SiguienteFolioAsync(CancellationToken ct) =>
        (await db.Responsivas.MaxAsync(r => (int?)r.Folio, ct) ?? 0) + 1;

    /// <summary>Si dos usuarios asignan el mismo equipo al mismo tiempo, el índice único de la BD lo detiene.</summary>
    private async Task GuardarAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException?.Message is { } m &&
                                           (m.Contains(SistemasDbContext.IndiceActivoAsignado) ||
                                            m.Contains(SistemasDbContext.IndiceLineaAsignada) ||
                                            m.Contains("Asignaciones.ActivoId") || m.Contains("Asignaciones.LineaMovilId")))
        {
            throw new ReglaNegocioException("Otro usuario asignó uno de estos artículos hace un momento. Recarga la página e inténtalo de nuevo.");
        }
        catch (DbUpdateException ex) when (ex.InnerException?.Message is { } m && m.Contains("Folio"))
        {
            throw new ReglaNegocioException("Se generó otra responsiva al mismo tiempo. Inténtalo de nuevo.");
        }
    }
}
