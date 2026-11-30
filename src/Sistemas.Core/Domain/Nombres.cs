namespace Sistemas.Core.Domain;

/// <summary>Textos para mostrar los enums en pantalla y en las cartas.</summary>
public static class Nombres
{
    public static string Texto(this UsoActivo v) => v switch
    {
        UsoActivo.Asignacion => "Asignación / resguardo",
        UsoActivo.Prestamo => "Préstamo temporal",
        _ => v.ToString(),
    };

    public static string Texto(this EstadoActivo v) => v switch
    {
        EstadoActivo.EnReparacion => "En reparación",
        EstadoActivo.Retornado => "Retornado a su dueño",
        _ => v.ToString(),
    };

    public static string Texto(this OrigenActivo v) => v switch
    {
        OrigenActivo.Propio => "Propio",
        OrigenActivo.Externo => "Externo (importación temporal)",
        _ => v.ToString(),
    };

    public static string Texto(this TipoAsignacion v) => v switch
    {
        TipoAsignacion.Prestamo => "Préstamo",
        _ => v.ToString(),
    };

    public static string Texto(this TipoResponsiva v) => v switch
    {
        TipoResponsiva.Devolucion => "Devolución",
        _ => v.ToString(),
    };

    public static string Texto(this CategoriaActivo v) => v switch
    {
        CategoriaActivo.Movil => "Móvil",
        CategoriaActivo.Computo => "Cómputo",
        CategoriaActivo.Periferico => "Periférico",
        _ => v.ToString(),
    };

    public static string Texto(this TipoEvento v) => v switch
    {
        TipoEvento.Asignacion => "Asignación",
        TipoEvento.Devolucion => "Devolución",
        TipoEvento.Reparacion => "Reparación",
        _ => v.ToString(),
    };

    public static string Texto(this EstadoLinea v) => v.ToString();
}
