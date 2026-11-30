namespace Sistemas.Core.Domain;

/// <summary>
/// Equivalente a los campos CreatedBy / CreationTimestamp / ModifiedBy / ModificationTimestamp de FileMaker.
/// Los llena <see cref="Data.SistemasDbContext"/> al guardar.
/// </summary>
public abstract class EntidadAuditada
{
    public DateTime CreadoEn { get; set; }
    public string CreadoPor { get; set; } = "";
    public DateTime? ModificadoEn { get; set; }
    public string? ModificadoPor { get; set; }
}
