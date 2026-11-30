namespace Sistemas.Core.Domain;

/// <summary>Agrupa los tipos de activo. Sirve para filtrar y para saber qué campos mostrar.</summary>
public enum CategoriaActivo
{
    Movil = 1,
    Computo = 2,
    Periferico = 3,
    Otro = 9,
}

/// <summary>
/// Para qué existe el equipo. Es una propiedad del activo, no de la asignación.
/// </summary>
public enum UsoActivo
{
    /// <summary>Se entrega en resguardo indefinido a un empleado o a un departamento (p. ej. el celular de un gerente, la PC de recepción).</summary>
    Asignacion = 1,

    /// <summary>Pertenece al pool de préstamo temporal: solo sale como préstamo y siempre con fecha compromiso de devolución.</summary>
    Prestamo = 2,
}

/// <summary>De quién es el equipo.</summary>
public enum OrigenActivo
{
    /// <summary>Propiedad de la empresa.</summary>
    Propio = 1,

    /// <summary>Propiedad de otra empresa, ingresado por importación temporal (con pedimento). Debe retornarse a su dueño.</summary>
    Externo = 2,
}

public enum EstadoActivo
{
    /// <summary>En operación. Puede asignarse si no tiene asignación activa.</summary>
    Alta = 1,
    EnReparacion = 2,
    Baja = 3,

    /// <summary>Solo equipo externo: se regresó (exportó) a la empresa dueña.</summary>
    Retornado = 4,
}

public enum TipoAsignacion
{
    /// <summary>Resguardo sin fecha de devolución.</summary>
    Resguardo = 1,

    /// <summary>Préstamo temporal con fecha compromiso.</summary>
    Prestamo = 2,
}

public enum TipoResponsiva
{
    Entrega = 1,
    Devolucion = 2,
}

public enum EstadoLinea
{
    Activa = 1,
    Suspendida = 2,
    Cancelada = 3,
}

public enum TipoEvento
{
    Nota = 1,
    Incidencia = 2,
    Alta = 3,
    Cambio = 4,
    Asignacion = 5,
    Devolucion = 6,
    Baja = 7,
    Reparacion = 8,
    Retorno = 9,
}
