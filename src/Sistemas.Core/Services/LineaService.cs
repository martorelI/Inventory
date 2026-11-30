using Microsoft.EntityFrameworkCore;
using Sistemas.Core.Data;
using Sistemas.Core.Domain;

namespace Sistemas.Core.Services;

public class LineaService(SistemasDbContext db, IUsuarioActual usuario, TimeProvider reloj)
{
    private static readonly Dictionary<string, string> CamposRastreados = new()
    {
        [nameof(LineaMovil.Numero)] = "Número",
        [nameof(LineaMovil.Operador)] = "Operador",
        [nameof(LineaMovil.Iccid)] = "ICCID (SIM)",
        [nameof(LineaMovil.PlanContratado)] = "Plan",
        [nameof(LineaMovil.RentaMensual)] = "Renta mensual",
        [nameof(LineaMovil.FinPlazoForzoso)] = "Fin de plazo forzoso",
        [nameof(LineaMovil.UltimaRenovacion)] = "Última renovación",
        [nameof(LineaMovil.DepartamentoPropietarioId)] = "Departamento que paga",
    };

    public async Task<LineaMovil> CrearAsync(LineaMovil datos, CancellationToken ct = default)
    {
        Normalizar(datos);
        await ValidarAsync(datos, ct);
        datos.Estado = EstadoLinea.Activa;
        db.LineasMoviles.Add(datos);
        db.Eventos.Add(Evento(datos, TipoEvento.Alta, "Alta de la línea."));
        await db.SaveChangesAsync(ct);
        return datos;
    }

    public async Task ActualizarAsync(int id, LineaMovil datos, CancellationToken ct = default)
    {
        var linea = await db.LineasMoviles.FindAsync([id], ct) ?? throw new ReglaNegocioException("La línea no existe.");
        Normalizar(datos);
        datos.Id = id;
        await ValidarAsync(datos, ct);

        var entry = db.Entry(linea);
        entry.CurrentValues.SetValues(datos);
        entry.Property(l => l.Estado).IsModified = false;
        entry.Property(l => l.CreadoEn).IsModified = false;
        entry.Property(l => l.CreadoPor).IsModified = false;
        foreach (var p in entry.Properties.Where(p => p.IsModified && CamposRastreados.ContainsKey(p.Metadata.Name)))
        {
            if (Equals(p.OriginalValue, p.CurrentValue)) continue;
            var antes = await FormatoAsync(p.Metadata.Name, p.OriginalValue, ct);
            var despues = await FormatoAsync(p.Metadata.Name, p.CurrentValue, ct);
            db.Eventos.Add(Evento(linea, TipoEvento.Cambio, $"{CamposRastreados[p.Metadata.Name]}: \"{antes}\" → \"{despues}\"."));
        }
        await db.SaveChangesAsync(ct);
    }

    public async Task CambiarEstadoAsync(int id, EstadoLinea nuevo, string motivo, CancellationToken ct = default)
    {
        var linea = await db.LineasMoviles.FindAsync([id], ct) ?? throw new ReglaNegocioException("La línea no existe.");
        if (string.IsNullOrWhiteSpace(motivo)) throw new ReglaNegocioException("Indica el motivo.");
        if (linea.Estado == nuevo) return;
        if (nuevo == EstadoLinea.Cancelada &&
            await db.Asignaciones.AnyAsync(a => a.LineaMovilId == id && a.FechaDevolucion == null, ct))
            throw new ReglaNegocioException($"La línea {linea.Numero} está asignada. Registra la devolución antes de cancelarla.");

        db.Eventos.Add(Evento(linea, nuevo == EstadoLinea.Cancelada ? TipoEvento.Baja : TipoEvento.Cambio,
            $"Estado: {linea.Estado} → {nuevo}. Motivo: {motivo.Trim()}"));
        linea.Estado = nuevo;
        await db.SaveChangesAsync(ct);
    }

    public async Task AgregarNotaAsync(int id, TipoEvento tipo, string detalle, CancellationToken ct = default)
    {
        if (tipo is not (TipoEvento.Nota or TipoEvento.Incidencia))
            throw new ReglaNegocioException("Solo se pueden capturar notas o incidencias.");
        if (string.IsNullOrWhiteSpace(detalle)) throw new ReglaNegocioException("Escribe el detalle.");
        var linea = await db.LineasMoviles.FindAsync([id], ct) ?? throw new ReglaNegocioException("La línea no existe.");
        db.Eventos.Add(Evento(linea, tipo, detalle.Trim()));
        await db.SaveChangesAsync(ct);
    }

    private static void Normalizar(LineaMovil l)
    {
        l.Numero = Texto.SoloDigitos(l.Numero) ?? "";
        l.Iccid = Texto.SoloDigitos(l.Iccid);
        l.Operador = Texto.Limpio(l.Operador) ?? "";
        l.PlanContratado = Texto.Limpio(l.PlanContratado);
    }

    private async Task ValidarAsync(LineaMovil l, CancellationToken ct)
    {
        var errores = new List<string>();
        if (l.Numero.Length != 10) errores.Add("El número debe tener 10 dígitos.");
        if (l.Operador.Length == 0) errores.Add("Selecciona el operador.");
        if (await db.LineasMoviles.AnyAsync(x => x.Numero == l.Numero && x.Id != l.Id, ct))
            errores.Add($"Ya existe la línea {l.Numero}.");
        if (l.Iccid is { Length: < 18 or > 22 }) errores.Add("El ICCID debe tener entre 18 y 22 dígitos.");
        if (errores.Count > 0) throw new ReglaNegocioException(errores);
    }

    private async Task<string> FormatoAsync(string campo, object? v, CancellationToken ct) => v switch
    {
        null => "",
        DateOnly d => d.ToString("dd/MM/yyyy"),
        int id when campo == nameof(LineaMovil.DepartamentoPropietarioId) =>
            (await db.Departamentos.FindAsync([id], ct))?.Nombre ?? id.ToString(),
        _ => v.ToString() ?? "",
    };

    private EventoBitacora Evento(LineaMovil l, TipoEvento tipo, string detalle) => new()
    {
        LineaMovil = l,
        Fecha = reloj.GetLocalNow().DateTime,
        Tipo = tipo,
        Detalle = detalle,
        Usuario = usuario.Nombre,
    };
}
