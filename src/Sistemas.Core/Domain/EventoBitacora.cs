namespace Sistemas.Core.Domain;

/// <summary>
/// Bitácora por activo o por línea. Une AnotacionesEquiposMoviles, AnotacionesLineasMoviles e
/// Inventario_RegistroDeCambios. Los cambios de campos clave, asignaciones, devoluciones y bajas se registran solos.
/// </summary>
public class EventoBitacora
{
    public int Id { get; set; }
    public int? ActivoId { get; set; }
    public Activo? Activo { get; set; }
    public int? LineaMovilId { get; set; }
    public LineaMovil? LineaMovil { get; set; }
    public int? AsignacionId { get; set; }
    public DateTime Fecha { get; set; }
    public TipoEvento Tipo { get; set; }
    public string Detalle { get; set; } = "";
    public string Usuario { get; set; } = "";
}
