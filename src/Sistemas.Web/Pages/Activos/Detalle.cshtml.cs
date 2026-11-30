using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Sistemas.Core.Data;
using Sistemas.Core.Domain;
using Sistemas.Core.Services;

namespace Sistemas.Web.Pages.Activos;

public class DetalleModel(SistemasDbContext db, ConsultasService consultas, ActivoService servicio, TimeProvider reloj) : PageModel
{
    public Activo Activo { get; private set; } = null!;
    public Asignacion? Actual { get; private set; }
    public List<Asignacion> Historial { get; private set; } = [];
    public List<EventoBitacora> Bitacora { get; private set; } = [];
    public DateOnly Hoy { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var a = await db.Activos.AsNoTracking()
            .Include(x => x.TipoActivo).Include(x => x.DepartamentoPropietario)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (a is null) return NotFound();
        Activo = a;
        Hoy = reloj.Hoy();
        Historial = await consultas.HistorialActivoAsync(id);
        Actual = Historial.FirstOrDefault(h => h.EstaActiva);
        Bitacora = await consultas.BitacoraActivoAsync(id);
        return Page();
    }

    public async Task<IActionResult> OnPostNotaAsync(int id, TipoEvento tipo, string detalle) =>
        await Ejecutar(id, () => servicio.AgregarNotaAsync(id, tipo, detalle), "Anotación agregada.");

    public async Task<IActionResult> OnPostEstadoAsync(int id, EstadoActivo estado, string motivo) =>
        await Ejecutar(id, () => servicio.CambiarEstadoAsync(id, estado, motivo), "Estado actualizado.");

    private async Task<IActionResult> Ejecutar(int id, Func<Task> accion, string ok)
    {
        try
        {
            await accion();
            TempData["Ok"] = ok;
        }
        catch (ReglaNegocioException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToPage(new { id });
    }
}
