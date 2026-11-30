namespace Sistemas.Web.Infraestructura;

/// <summary>Textos configurables de las cartas (sección "Responsiva" de appsettings.json).</summary>
public class OpcionesResponsiva
{
    /// <summary>Nombre de la empresa como aparece en las cartas.</summary>
    public string Empresa { get; set; } = "";
    public string Ciudad { get; set; } = "";
    /// <summary>Nombre o puesto que firma por parte de la empresa.</summary>
    public string FirmaAdministracion { get; set; } = "Administración";
    /// <summary>Importe del depósito opcional por cable y cargador. Vacío para omitir el párrafo.</summary>
    public string? DepositoAccesorios { get; set; }
}
