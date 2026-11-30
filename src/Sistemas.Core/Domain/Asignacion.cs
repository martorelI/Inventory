namespace Sistemas.Core.Domain;

/// <summary>
/// Un artículo (un activo O una línea) en manos de un poseedor (un empleado O un departamento) durante un periodo.
/// El historial de un equipo es simplemente la lista de sus asignaciones; la activa es la que no tiene FechaDevolucion.
/// La base de datos impide que un mismo activo o línea tenga dos asignaciones activas.
/// </summary>
public class Asignacion : EntidadAuditada
{
    public int Id { get; set; }
    public TipoAsignacion Tipo { get; set; }

    // ---- Qué se entrega (exactamente uno) ----
    public int? ActivoId { get; set; }
    public Activo? Activo { get; set; }
    public int? LineaMovilId { get; set; }
    public LineaMovil? LineaMovil { get; set; }

    // ---- A quién (exactamente uno) ----
    public int? EmpleadoId { get; set; }
    public Empleado? Empleado { get; set; }
    public int? DepartamentoId { get; set; }
    public Departamento? Departamento { get; set; }

    // ---- Entrega ----
    public int ResponsivaEntregaId { get; set; }
    public Responsiva? ResponsivaEntrega { get; set; }
    public DateOnly FechaAsignacion { get; set; }
    /// <summary>Obligatoria en préstamos.</summary>
    public DateOnly? FechaCompromiso { get; set; }
    public string? AccesoriosEntregados { get; set; }
    public string? ObservacionesEntrega { get; set; }
    public string AsignadoPor { get; set; } = "";

    // ---- Devolución ----
    public DateOnly? FechaDevolucion { get; set; }
    public int? ResponsivaDevolucionId { get; set; }
    public Responsiva? ResponsivaDevolucion { get; set; }
    public string? AccesoriosDevueltos { get; set; }
    public string? CondicionDevolucion { get; set; }
    public string? ObservacionesDevolucion { get; set; }
    public string? RecibidoPor { get; set; }

    public bool EstaActiva => FechaDevolucion is null;

    public bool EstaVencida(DateOnly hoy) =>
        EstaActiva && Tipo == TipoAsignacion.Prestamo && FechaCompromiso is { } f && f < hoy;

    public string Poseedor => Empleado?.Etiqueta ?? (Departamento is null ? "" : $"Depto. {Departamento.Nombre}");
    public string Articulo => Activo?.Etiqueta ?? LineaMovil?.Etiqueta ?? "";
}
