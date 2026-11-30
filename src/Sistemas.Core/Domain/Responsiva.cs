namespace Sistemas.Core.Domain;

/// <summary>
/// Carta responsiva (entrega) o carta de devolución. Agrupa los artículos que se entregaron o recibieron juntos
/// y lleva el folio consecutivo (equivalente a FolioAsignacion de FileMaker).
/// </summary>
public class Responsiva : EntidadAuditada
{
    public int Id { get; set; }
    public int Folio { get; set; }
    public TipoResponsiva Tipo { get; set; }
    public DateOnly Fecha { get; set; }

    public int? EmpleadoId { get; set; }
    public Empleado? Empleado { get; set; }
    public int? DepartamentoId { get; set; }
    public Departamento? Departamento { get; set; }

    public string GeneradaPor { get; set; } = "";
    public string? Observaciones { get; set; }

    /// <summary>Escaneo de la carta firmada.</summary>
    public int? DocumentoFirmadoId { get; set; }
    public Documento? DocumentoFirmado { get; set; }

    public List<Asignacion> AsignacionesEntregadas { get; set; } = [];
    public List<Asignacion> AsignacionesDevueltas { get; set; } = [];

    public List<Asignacion> Articulos => Tipo == TipoResponsiva.Entrega ? AsignacionesEntregadas : AsignacionesDevueltas;
}

public class Documento
{
    public int Id { get; set; }
    public string NombreArchivo { get; set; } = "";
    public string ContentType { get; set; } = "application/octet-stream";
    public byte[] Contenido { get; set; } = [];
    public DateTime SubidoEn { get; set; }
    public string SubidoPor { get; set; } = "";
}
