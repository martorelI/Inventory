using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Sistemas.Core.Domain;
using Sistemas.Core.Services;

namespace Sistemas.Web.Pages.Asignaciones;

public class IndexModel(ConsultasService consultas, AsignacionService servicio, TimeProvider reloj) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public TipoAsignacion? Tipo { get; set; }
    [BindProperty(SupportsGet = true)] public string? Que { get; set; }
    [BindProperty(SupportsGet = true)] public bool SoloVencidos { get; set; }

    public List<Asignacion> Filas { get; private set; } = [];
    public DateOnly Hoy { get; private set; }

    public async Task OnGetAsync()
    {
        Hoy = reloj.Hoy();
        var q = consultas.AsignacionesActivas();
        if (Tipo is not null) q = q.Where(a => a.Tipo == Tipo);
        if (Que == "equipos") q = q.Where(a => a.ActivoId != null);
        if (Que == "lineas") q = q.Where(a => a.LineaMovilId != null);
        var hoy = Hoy;
        if (SoloVencidos) q = q.Where(a => a.Tipo == TipoAsignacion.Prestamo && a.FechaCompromiso < hoy);
        if (!string.IsNullOrWhiteSpace(Q))
        {
            var t = Q.Trim();
            q = q.Where(a => a.Activo!.AssetTag!.Contains(t) || a.Activo!.Serie!.Contains(t) || a.Activo!.Modelo!.Contains(t) ||
                             a.LineaMovil!.Numero.Contains(t) || a.Empleado!.Nombre.Contains(t) || a.Empleado!.ApellidoPaterno.Contains(t) ||
                             a.Empleado!.NumeroEmpleado.Contains(t) || a.Departamento!.Nombre.Contains(t));
        }
        Filas = await q.OrderBy(a => a.FechaCompromiso == null).ThenBy(a => a.FechaCompromiso).ThenByDescending(a => a.FechaAsignacion).ToListAsync();
    }

    public async Task<IActionResult> OnPostExtenderAsync(int id, DateOnly fecha)
    {
        try { await servicio.ExtenderPrestamoAsync(id, fecha); TempData["Ok"] = "Préstamo extendido."; }
        catch (ReglaNegocioException ex) { TempData["Error"] = ex.Message; }
        return RedirectToPage(new { Q, Tipo, Que, SoloVencidos });
    }
}
