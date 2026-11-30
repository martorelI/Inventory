using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Sistemas.Core.Data;
using Sistemas.Core.Domain;
using Sistemas.Core.Services;

namespace Sistemas.Web.Pages.Lineas;

public class DetalleModel(SistemasDbContext db, ConsultasService consultas, LineaService servicio) : PageModel
{
    public LineaMovil Linea { get; private set; } = null!;
    public Asignacion? Actual { get; private set; }
    public List<Asignacion> Historial { get; private set; } = [];
    public List<EventoBitacora> Bitacora { get; private set; } = [];
    /// <summary>Equipo que el mismo poseedor recibió en la misma responsiva (normalmente el celular donde está la SIM).</summary>
    public Asignacion? EquipoConjunto { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var l = await db.LineasMoviles.AsNoTracking().Include(x => x.DepartamentoPropietario).FirstOrDefaultAsync(x => x.Id == id);
        if (l is null) return NotFound();
        Linea = l;
        Historial = await consultas.HistorialLineaAsync(id);
        Actual = Historial.FirstOrDefault(h => h.EstaActiva);
        if (Actual is not null)
            EquipoConjunto = await consultas.AsignacionesActivas()
                .FirstOrDefaultAsync(a => a.ResponsivaEntregaId == Actual.ResponsivaEntregaId && a.ActivoId != null);
        Bitacora = await consultas.BitacoraLineaAsync(id);
        return Page();
    }

    public async Task<IActionResult> OnPostNotaAsync(int id, TipoEvento tipo, string detalle) =>
        await Ejecutar(id, () => servicio.AgregarNotaAsync(id, tipo, detalle), "Anotación agregada.");

    public async Task<IActionResult> OnPostEstadoAsync(int id, EstadoLinea estado, string motivo) =>
        await Ejecutar(id, () => servicio.CambiarEstadoAsync(id, estado, motivo), "Estado actualizado.");

    private async Task<IActionResult> Ejecutar(int id, Func<Task> accion, string ok)
    {
        try { await accion(); TempData["Ok"] = ok; }
        catch (ReglaNegocioException ex) { TempData["Error"] = ex.Message; }
        return RedirectToPage(new { id });
    }
}
