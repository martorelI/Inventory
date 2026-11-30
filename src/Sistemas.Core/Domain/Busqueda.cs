using System.Globalization;
using System.Text;

namespace Sistemas.Core.Domain;

/// <summary>
/// Entidad con un campo de búsqueda precalculado: los textos relevantes en minúsculas y sin acentos.
/// Así "lopez" encuentra "López" en cualquier base de datos (SQLite compara texto distinguiendo mayúsculas y acentos).
/// El campo se recalcula en <see cref="Data.SistemasDbContext"/> cada vez que se guarda la entidad.
/// </summary>
public interface IBuscable
{
    string TextoBusqueda { get; set; }
    string ComponerTextoBusqueda();
}

public static class Busqueda
{
    /// <summary>Minúsculas, sin acentos ni diéresis y con espacios simples. Se aplica igual al dato y al término buscado.</summary>
    public static string Normalizar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return "";
        var sb = new StringBuilder(texto.Length);
        var espacio = false;
        foreach (var c in texto.Trim().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsWhiteSpace(c))
            {
                if (!espacio) sb.Append(' ');
                espacio = true;
                continue;
            }
            espacio = false;
            sb.Append(char.ToLowerInvariant(c));
        }
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    public static string Componer(params string?[] partes) =>
        Normalizar(string.Join(' ', partes.Where(p => !string.IsNullOrWhiteSpace(p))));
}
