namespace Sistemas.Core.Domain;

/// <summary>Número celular contratado con un operador. Se asigna por separado del equipo.</summary>
public class LineaMovil : EntidadAuditada, IBuscable
{
    public int Id { get; set; }

    /// <summary>10 dígitos, solo números.</summary>
    public string Numero { get; set; } = "";
    public string Operador { get; set; } = "";
    /// <summary>ICCID de la SIM (19-20 dígitos; se guarda como texto).</summary>
    public string? Iccid { get; set; }

    /// <summary>Departamento que paga la línea. Null = Sistemas.</summary>
    public int? DepartamentoPropietarioId { get; set; }
    public Departamento? DepartamentoPropietario { get; set; }

    public string? PlanContratado { get; set; }
    public decimal? RentaMensual { get; set; }
    public string? NumeroCuenta { get; set; }
    public string? NumeroContrato { get; set; }
    public DateOnly? FechaContratacion { get; set; }
    /// <summary>Fin del plazo forzoso. Después de esta fecha se puede renovar o cancelar sin penalización.</summary>
    public DateOnly? FinPlazoForzoso { get; set; }
    public DateOnly? UltimaRenovacion { get; set; }
    public bool SoloDatos { get; set; }
    public bool Prepago { get; set; }
    public EstadoLinea Estado { get; set; } = EstadoLinea.Activa;
    public string? Notas { get; set; }

    public List<Asignacion> Asignaciones { get; set; } = [];
    public List<EventoBitacora> Eventos { get; set; } = [];

    public string Etiqueta => $"{Numero} - {Operador}";

    public string TextoBusqueda { get; set; } = "";
    public string ComponerTextoBusqueda() =>
        Busqueda.Componer(Numero, Operador, Iccid, PlanContratado, NumeroCuenta, NumeroContrato, Notas);
}
