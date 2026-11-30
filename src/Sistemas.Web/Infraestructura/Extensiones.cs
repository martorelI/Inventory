using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Sistemas.Core.Services;

namespace Sistemas.Web.Infraestructura;

public static class Extensiones
{
    /// <summary>Muestra los errores de una regla de negocio en el resumen de validación del formulario.</summary>
    public static void Agregar(this ModelStateDictionary modelState, ReglaNegocioException ex)
    {
        foreach (var e in ex.Errores) modelState.AddModelError(string.Empty, e);
    }

    /// <summary>Lista de opciones para un enum usando el texto en español.</summary>
    public static IEnumerable<SelectListItem> Opciones<T>(Func<T, string> texto) where T : struct, Enum =>
        Enum.GetValues<T>().Select(v => new SelectListItem(texto(v), v.ToString()));
}
