namespace Sistemas.Core.Services;

/// <summary>Usuario que realiza la operación (equivalente a Get(AccountName) de FileMaker).</summary>
public interface IUsuarioActual
{
    string Nombre { get; }
}

/// <summary>Violación de una regla de negocio. El mensaje se muestra tal cual al usuario.</summary>
public class ReglaNegocioException(IReadOnlyList<string> errores)
    : Exception(string.Join(Environment.NewLine, errores))
{
    public IReadOnlyList<string> Errores { get; } = errores;

    public ReglaNegocioException(string error) : this([error]) { }
}

internal static class Texto
{
    /// <summary>Trim y null si queda vacío (equivale al auto-enter Trim ( Self ) de FileMaker).</summary>
    public static string? Limpio(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    public static string? Mayusculas(string? s) => Limpio(s)?.ToUpperInvariant();

    /// <summary>Deja solo dígitos (teléfonos, IMEI, ICCID).</summary>
    public static string? SoloDigitos(string? s)
    {
        if (s is null) return null;
        var d = new string(s.Where(char.IsDigit).ToArray());
        return d.Length == 0 ? null : d;
    }
}

public static class Fechas
{
    public static DateOnly Hoy(this TimeProvider reloj) => DateOnly.FromDateTime(reloj.GetLocalNow().DateTime);
}

/// <summary>
/// Reloj con la zona horaria de la empresa, independiente de la del servidor (un VPS suele estar en UTC).
/// Todas las fechas "de hoy" y las marcas de tiempo de la bitácora usan esta zona.
/// </summary>
public class RelojEmpresa(TimeZoneInfo zona) : TimeProvider
{
    public override TimeZoneInfo LocalTimeZone => zona;
}
