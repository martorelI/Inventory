namespace Sistemas.Core.Domain;

public class Departamento : EntidadAuditada, IBuscable
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public bool Activo { get; set; } = true;

    public string TextoBusqueda { get; set; } = "";
    public string ComponerTextoBusqueda() => Busqueda.Componer(Nombre);
}

public class Empleado : EntidadAuditada, IBuscable
{
    public int Id { get; set; }

    /// <summary>Texto para no perder ceros a la izquierda; facilita el enlace futuro con Active Directory (employeeID).</summary>
    public string NumeroEmpleado { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string ApellidoPaterno { get; set; } = "";
    public string? ApellidoMaterno { get; set; }
    public string? Puesto { get; set; }
    public int? DepartamentoId { get; set; }
    public Departamento? Departamento { get; set; }
    public string? CorreoLaboral { get; set; }
    public string? CorreoPersonal { get; set; }

    /// <summary>False cuando el empleado causa baja. Ya no se le puede asignar nada.</summary>
    public bool Activo { get; set; } = true;

    public string ApellidosNombres =>
        string.Join(' ', new[] { ApellidoPaterno, ApellidoMaterno, Nombre }.Where(s => !string.IsNullOrWhiteSpace(s)));

    /// <summary>Equivalente al campo Empleado_Asignacion de FileMaker, solo para mostrar.</summary>
    public string Etiqueta => $"{ApellidosNombres} - {NumeroEmpleado}";

    public string TextoBusqueda { get; set; } = "";
    public string ComponerTextoBusqueda() =>
        Busqueda.Componer(NumeroEmpleado, Nombre, ApellidoPaterno, ApellidoMaterno, Puesto, CorreoLaboral);
}
