namespace Sistemas.Core.Domain;

/// <summary>Catálogo de tipos (Celular, Laptop, Monitor...). Reemplaza las listas TipoEquipoMovil y TipoEquipo.</summary>
public class TipoActivo
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public CategoriaActivo Categoria { get; set; }
    public bool Activo { get; set; } = true;
}

/// <summary>
/// Cualquier equipo físico controlado por Sistemas. Consolida las tablas EquiposMoviles e Inventario de FileMaker.
/// Los campos específicos de móvil o de cómputo son opcionales y la UI los muestra según la categoría del tipo.
/// </summary>
public class Activo : EntidadAuditada, IBuscable
{
    public int Id { get; set; }

    /// <summary>Etiqueta física (Asset Tag / AssetID). Se guarda en mayúsculas y sin espacios.</summary>
    public string? AssetTag { get; set; }
    public string? Serie { get; set; }

    public int TipoActivoId { get; set; }
    public TipoActivo? TipoActivo { get; set; }

    public string? Marca { get; set; }
    public string? Modelo { get; set; }
    public string? IdentificadorModelo { get; set; }
    public string? Especificaciones { get; set; }

    // ---- Origen: propio o externo (importación temporal) ----

    public OrigenActivo Origen { get; set; } = OrigenActivo.Propio;

    /// <summary>Solo externos: empresa dueña del equipo (p. ej. el cliente o la matriz que lo envió).</summary>
    public string? PropietarioExterno { get; set; }

    /// <summary>Solo externos: número de pedimento de importación temporal (15 dígitos: año, aduana, patente, consecutivo).</summary>
    public string? NumeroPedimento { get; set; }
    public DateOnly? FechaPedimento { get; set; }
    public string? NumeroParte { get; set; }

    /// <summary>Solo externos: fecha en que debe retornarse a su dueño, si existe un plazo.</summary>
    public DateOnly? FechaLimiteRetorno { get; set; }

    // ---- Propiedad interna y propósito ----

    /// <summary>
    /// Departamento al que pertenece el equipo (quién lo pidió / quién lo paga o, si es externo, quién lo recibió).
    /// Null = equipo de Sistemas (pool general). Es independiente de a quién está asignado en este momento.
    /// </summary>
    public int? DepartamentoPropietarioId { get; set; }
    public Departamento? DepartamentoPropietario { get; set; }

    public UsoActivo Uso { get; set; } = UsoActivo.Asignacion;
    public EstadoActivo Estado { get; set; } = EstadoActivo.Alta;

    /// <summary>Ubicación física (área de planta, oficina...).</summary>
    public string? Ubicacion { get; set; }

    // ---- Adquisición y valor ----
    public DateOnly? FechaAdquisicion { get; set; }
    public string? LoteAdquisicion { get; set; }
    public decimal? Valor { get; set; }
    public decimal? PorcentajeDepreciacionAnual { get; set; }

    public string? AccesoriosOriginales { get; set; }
    public string? Observaciones { get; set; }

    // ---- Red (móvil y cómputo) ----
    public string? MacAddress { get; set; }

    // ---- Específicos de móvil ----
    public string? Imei1 { get; set; }
    public string? Imei2 { get; set; }
    /// <summary>Cuenta Google/Apple con la que está enrolado el dispositivo. La contraseña NO se guarda aquí.</summary>
    public string? CuentaDispositivo { get; set; }
    public string? BloqueoOperador { get; set; }

    // ---- Específicos de cómputo ----
    public string? NombreEquipo { get; set; }
    public string? DireccionIp { get; set; }
    public string? Cpu { get; set; }
    public int? RamGb { get; set; }

    public bool EsExterno => Origen == OrigenActivo.Externo;

    /// <summary>Pedimento con el formato usual: año, aduana, patente, consecutivo (26 40 3456 6001234).</summary>
    public string? PedimentoConFormato => NumeroPedimento is { Length: 15 } p
        ? $"{p[..2]} {p[2..4]} {p[4..8]} {p[8..]}"
        : NumeroPedimento;

    public List<Asignacion> Asignaciones { get; set; } = [];
    public List<EventoBitacora> Eventos { get; set; } = [];

    public string TextoBusqueda { get; set; } = "";
    public string ComponerTextoBusqueda() => Busqueda.Componer(
        AssetTag, Serie, Marca, Modelo, IdentificadorModelo, Imei1, Imei2, MacAddress, NombreEquipo,
        DireccionIp, Ubicacion, PropietarioExterno, NumeroPedimento, NumeroParte);

    public string Descripcion =>
        string.Join(' ', new[] { TipoActivo?.Nombre, Marca, Modelo }.Where(s => !string.IsNullOrWhiteSpace(s)))
        + (string.IsNullOrWhiteSpace(Serie) ? "" : $" (S/N {Serie})");

    /// <summary>Etiqueta corta para listas: Asset tag si existe, si no la serie.</summary>
    public string Etiqueta => $"{AssetTag ?? Serie ?? $"#{Id}"} - {Marca} {Modelo}".Trim();

    /// <summary>Valor en libros con depreciación en línea recta. Null si faltan datos.</summary>
    public decimal? ValorDepreciado(DateOnly fecha)
    {
        if (Valor is null || PorcentajeDepreciacionAnual is null || FechaAdquisicion is null) return Valor;
        var anios = (fecha.DayNumber - FechaAdquisicion.Value.DayNumber) / 365.25m;
        if (anios <= 0) return Valor;
        var valor = Valor.Value * (1 - PorcentajeDepreciacionAnual.Value / 100m * anios);
        return Math.Round(Math.Max(0, valor), 2);
    }
}
