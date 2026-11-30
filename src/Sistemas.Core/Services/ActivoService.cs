using Microsoft.EntityFrameworkCore;
using Sistemas.Core.Data;
using Sistemas.Core.Domain;

namespace Sistemas.Core.Services;

/// <summary>
/// Alta, edición y baja de activos. Los cambios en campos clave quedan en la bitácora automáticamente
/// (reemplaza los scripts ControlDeCambios_* de FileMaker, que dependían de triggers en el layout).
/// </summary>
public class ActivoService(SistemasDbContext db, IUsuarioActual usuario, TimeProvider reloj)
{
    /// <summary>Campos cuyo cambio se anota en la bitácora, con su nombre legible.</summary>
    private static readonly Dictionary<string, string> CamposRastreados = new()
    {
        [nameof(Activo.AssetTag)] = "Asset tag",
        [nameof(Activo.Serie)] = "Serie",
        [nameof(Activo.Imei1)] = "IMEI 1",
        [nameof(Activo.Imei2)] = "IMEI 2",
        [nameof(Activo.TipoActivoId)] = "Tipo",
        [nameof(Activo.Ubicacion)] = "Ubicación",
        [nameof(Activo.Origen)] = "Origen",
        [nameof(Activo.PropietarioExterno)] = "Propietario externo",
        [nameof(Activo.NumeroPedimento)] = "Pedimento",
        [nameof(Activo.FechaLimiteRetorno)] = "Fecha límite de retorno",
        [nameof(Activo.DepartamentoPropietarioId)] = "Departamento propietario",
        [nameof(Activo.Uso)] = "Uso",
        [nameof(Activo.NombreEquipo)] = "Nombre de equipo",
        [nameof(Activo.Valor)] = "Valor",
    };

    public async Task<Activo> CrearAsync(Activo datos, CancellationToken ct = default)
    {
        Normalizar(datos);
        await ValidarAsync(datos, ct);
        datos.Estado = EstadoActivo.Alta;
        db.Activos.Add(datos);
        db.Eventos.Add(Evento(datos, TipoEvento.Alta, "Alta del equipo."));
        await db.SaveChangesAsync(ct);
        return datos;
    }

    /// <summary>Copia los campos editables de <paramref name="datos"/> sobre el activo existente.</summary>
    public async Task ActualizarAsync(int id, Activo datos, CancellationToken ct = default)
    {
        var activo = await db.Activos.FindAsync([id], ct) ?? throw new ReglaNegocioException("El equipo no existe.");
        Normalizar(datos);
        datos.Id = id;
        await ValidarAsync(datos, ct);

        if (datos.Uso != activo.Uso && await TieneAsignacionActivaAsync(id, ct))
            throw new ReglaNegocioException("No se puede cambiar el uso (asignación / préstamo) mientras el equipo está entregado.");

        var entry = db.Entry(activo);
        entry.CurrentValues.SetValues(datos);
        // Estos campos no se editan desde el formulario.
        entry.Property(a => a.Estado).IsModified = false;
        entry.Property(a => a.CreadoEn).IsModified = false;
        entry.Property(a => a.CreadoPor).IsModified = false;

        foreach (var p in entry.Properties.Where(p => p.IsModified && CamposRastreados.ContainsKey(p.Metadata.Name)))
        {
            if (Equals(p.OriginalValue, p.CurrentValue)) continue;
            var antes = await DescribirAsync(p.Metadata.Name, p.OriginalValue, ct);
            var despues = await DescribirAsync(p.Metadata.Name, p.CurrentValue, ct);
            db.Eventos.Add(Evento(activo, TipoEvento.Cambio, $"{CamposRastreados[p.Metadata.Name]}: \"{antes}\" → \"{despues}\"."));
        }
        await db.SaveChangesAsync(ct);
    }

    public Task DarDeBajaAsync(int id, string motivo, CancellationToken ct = default) =>
        CambiarEstadoAsync(id, EstadoActivo.Baja, motivo, ct);

    public async Task CambiarEstadoAsync(int id, EstadoActivo nuevo, string motivo, CancellationToken ct = default)
    {
        var activo = await db.Activos.FindAsync([id], ct) ?? throw new ReglaNegocioException("El equipo no existe.");
        if (string.IsNullOrWhiteSpace(motivo)) throw new ReglaNegocioException("Indica el motivo.");
        if (activo.Estado == nuevo) return;
        if (nuevo != EstadoActivo.Alta && await TieneAsignacionActivaAsync(id, ct))
            throw new ReglaNegocioException($"{activo.Etiqueta} está entregado. Registra la devolución antes de cambiar su estado.");
        if (activo.Estado == EstadoActivo.Baja)
            throw new ReglaNegocioException("Un equipo dado de baja no puede reactivarse. Si fue un error, edítalo un administrador en la base de datos.");
        if (nuevo == EstadoActivo.Retornado && !activo.EsExterno)
            throw new ReglaNegocioException("Solo el equipo externo (importación temporal) se retorna a su dueño. Para equipo propio usa Baja.");

        var tipo = nuevo switch
        {
            EstadoActivo.Baja => TipoEvento.Baja,
            EstadoActivo.EnReparacion => TipoEvento.Reparacion,
            EstadoActivo.Retornado => TipoEvento.Retorno,
            _ => TipoEvento.Cambio,
        };
        db.Eventos.Add(Evento(activo, tipo, $"Estado: {activo.Estado} → {nuevo}. Motivo: {motivo.Trim()}"));
        activo.Estado = nuevo;
        await db.SaveChangesAsync(ct);
    }

    public async Task AgregarNotaAsync(int id, TipoEvento tipo, string detalle, CancellationToken ct = default)
    {
        if (tipo is not (TipoEvento.Nota or TipoEvento.Incidencia))
            throw new ReglaNegocioException("Solo se pueden capturar notas o incidencias.");
        if (string.IsNullOrWhiteSpace(detalle)) throw new ReglaNegocioException("Escribe el detalle.");
        var activo = await db.Activos.FindAsync([id], ct) ?? throw new ReglaNegocioException("El equipo no existe.");
        db.Eventos.Add(Evento(activo, tipo, detalle.Trim()));
        await db.SaveChangesAsync(ct);
    }

    private Task<bool> TieneAsignacionActivaAsync(int id, CancellationToken ct) =>
        db.Asignaciones.AnyAsync(a => a.ActivoId == id && a.FechaDevolucion == null, ct);

    private static void Normalizar(Activo a)
    {
        a.AssetTag = Texto.Mayusculas(a.AssetTag);
        a.Serie = Texto.Limpio(a.Serie);
        a.Marca = Texto.Limpio(a.Marca);
        a.Modelo = Texto.Limpio(a.Modelo);
        a.Ubicacion = Texto.Limpio(a.Ubicacion);
        a.Imei1 = Texto.SoloDigitos(a.Imei1);
        a.Imei2 = Texto.SoloDigitos(a.Imei2);
        a.MacAddress = Texto.Mayusculas(a.MacAddress)?.Replace('-', ':');
        a.NombreEquipo = Texto.Mayusculas(a.NombreEquipo);
        a.DireccionIp = Texto.Limpio(a.DireccionIp);
        if (a.Origen == OrigenActivo.Externo)
        {
            a.PropietarioExterno = Texto.Limpio(a.PropietarioExterno);
            a.NumeroPedimento = Texto.SoloDigitos(a.NumeroPedimento);
            a.NumeroParte = Texto.Limpio(a.NumeroParte);
        }
        else
        {
            // Los datos de importación solo aplican a equipo externo.
            a.PropietarioExterno = a.NumeroPedimento = a.NumeroParte = null;
            a.FechaPedimento = a.FechaLimiteRetorno = null;
        }
    }

    private async Task ValidarAsync(Activo a, CancellationToken ct)
    {
        var errores = new List<string>();
        if (a.AssetTag is null && a.Serie is null)
            errores.Add("Captura al menos el asset tag o la serie para poder identificar el equipo.");
        if (!await db.TiposActivo.AnyAsync(t => t.Id == a.TipoActivoId, ct))
            errores.Add("Selecciona el tipo de equipo.");
        if (a.AssetTag is not null && await db.Activos.AnyAsync(x => x.AssetTag == a.AssetTag && x.Id != a.Id, ct))
            errores.Add($"Ya existe otro equipo con el asset tag {a.AssetTag}.");
        if (a.Serie is not null && await db.Activos.AnyAsync(x => x.Serie == a.Serie && x.Id != a.Id, ct))
            errores.Add($"Ya existe otro equipo con la serie {a.Serie}.");
        if (a.Imei1 is { Length: not 15 } || a.Imei2 is { Length: not 15 })
            errores.Add("El IMEI debe tener 15 dígitos.");
        if (a.Origen == OrigenActivo.Externo && a.PropietarioExterno is null)
            errores.Add("Indica la empresa dueña del equipo externo.");
        if (a.NumeroPedimento is { Length: not 15 })
            errores.Add("El pedimento debe tener 15 dígitos (año, aduana, patente y consecutivo).");
        if (a.FechaLimiteRetorno is { } limite && a.FechaPedimento is { } fp && limite < fp)
            errores.Add("La fecha límite de retorno no puede ser anterior a la del pedimento.");
        if (a.Valor < 0 || a.PorcentajeDepreciacionAnual is < 0 or > 100)
            errores.Add("Revisa el valor y el porcentaje de depreciación.");
        if (errores.Count > 0) throw new ReglaNegocioException(errores);
    }

    private async Task<string> DescribirAsync(string campo, object? valor, CancellationToken ct)
    {
        if (valor is null) return "";
        if (valor is DateOnly d) return d.ToString("dd/MM/yyyy");
        return campo switch
        {
            nameof(Activo.TipoActivoId) => (await db.TiposActivo.FindAsync([valor], ct))?.Nombre ?? valor.ToString()!,
            nameof(Activo.Origen) => ((OrigenActivo)valor).Texto(),
            nameof(Activo.Uso) => ((UsoActivo)valor).Texto(),
            nameof(Activo.DepartamentoPropietarioId) => (await db.Departamentos.FindAsync([valor], ct))?.Nombre ?? valor.ToString()!,
            _ => valor.ToString() ?? "",
        };
    }

    private EventoBitacora Evento(Activo a, TipoEvento tipo, string detalle) => new()
    {
        Activo = a,
        Fecha = reloj.GetLocalNow().DateTime,
        Tipo = tipo,
        Detalle = detalle,
        Usuario = usuario.Nombre,
    };
}
