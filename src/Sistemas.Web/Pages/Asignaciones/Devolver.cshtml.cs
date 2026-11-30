using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Sistemas.Core.Data;
using Sistemas.Core.Domain;
using Sistemas.Core.Services;
using Sistemas.Web.Infraestructura;

namespace Sistemas.Web.Pages.Asignaciones;

/// <summary>
/// Devolución de uno o varios artículos de un mismo poseedor. Se llega con ?asignacionId= (desde un equipo),
/// ?empleadoId= o ?departamentoId=. Sin parámetros muestra un buscador de poseedores con artículos pendientes.
/// </summary>
public class DevolverModel(SistemasDbContext db, ConsultasService consultas, AsignacionService servicio, TimeProvider reloj) : PageModel
{
    [BindProperty(SupportsGet = true)] public int? EmpleadoId { get; set; }
    [BindProperty(SupportsGet = true)] public int? DepartamentoId { get; set; }
    [BindProperty] public DateOnly Fecha { get; set; }
    [BindProperty] public string? Observaciones { get; set; }
    [BindProperty] public List<int> Seleccion { get; set; } = [];
    /// <summary>Se leen del formulario como AccesoriosDevueltos[id] y Condicion[id].</summary>
    public Dictionary<int, string?> AccesoriosDevueltos { get; set; } = [];
    public Dictionary<int, string?> Condicion { get; set; } = [];

    public string? Poseedor { get; private set; }
    public List<Asignacion> Pendientes { get; private set; } = [];
    public record Opcion(string Url, string Texto, int Articulos);
    public List<Opcion> Poseedores { get; private set; } = [];
    public DateOnly Hoy { get; private set; }

    public async Task<IActionResult> OnGetAsync(int? asignacionId)
    {
        Fecha = reloj.Hoy();
        if (asignacionId is not null)
        {
            var a = await db.Asignaciones.AsNoTracking().FirstOrDefaultAsync(x => x.Id == asignacionId);
            if (a is null) return NotFound();
            if (a.FechaDevolucion is not null)
            {
                TempData["Error"] = "Ese artículo ya fue devuelto.";
                return RedirectToPage("Index");
            }
            EmpleadoId = a.EmpleadoId;
            DepartamentoId = a.DepartamentoId;
            Seleccion.Add(a.Id);
        }
        await CargarAsync();
        if (asignacionId is null) Seleccion = Pendientes.Select(p => p.Id).ToList();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        foreach (var id in Seleccion)
        {
            AccesoriosDevueltos[id] = Request.Form[$"AccesoriosDevueltos[{id}]"].FirstOrDefault();
            Condicion[id] = Request.Form[$"Condicion[{id}]"].FirstOrDefault();
        }
        var items = Seleccion.Select(id => new ItemDevolucion(id, AccesoriosDevueltos.GetValueOrDefault(id), Condicion.GetValueOrDefault(id))).ToList();
        try
        {
            var r = await servicio.DevolverAsync(new NuevaDevolucion(items, Fecha, Observaciones));
            TempData["Ok"] = $"Devolución registrada con folio {r.Folio}.";
            return RedirectToPage("/Responsivas/Ver", new { id = r.Id });
        }
        catch (ReglaNegocioException ex)
        {
            ModelState.Agregar(ex);
            await CargarAsync();
            return Page();
        }
    }

    private async Task CargarAsync()
    {
        Hoy = reloj.Hoy();
        if (EmpleadoId is null && DepartamentoId is null)
        {
            var activas = await consultas.AsignacionesActivas().ToListAsync();
            Poseedores = activas.GroupBy(a => (a.EmpleadoId, a.DepartamentoId))
                .Select(g => new Opcion(
                    g.Key.EmpleadoId is { } e ? Url.Page("Devolver", new { empleadoId = e })! : Url.Page("Devolver", new { departamentoId = g.Key.DepartamentoId })!,
                    g.First().Poseedor, g.Count()))
                .OrderBy(o => o.Texto).ToList();
            return;
        }
        var q = consultas.AsignacionesActivas();
        q = EmpleadoId is not null ? q.Where(a => a.EmpleadoId == EmpleadoId) : q.Where(a => a.DepartamentoId == DepartamentoId);
        Pendientes = await q.OrderBy(a => a.FechaAsignacion).ToListAsync();
        Poseedor = Pendientes.FirstOrDefault()?.Poseedor
                   ?? (EmpleadoId is not null ? (await db.Empleados.FindAsync(EmpleadoId))?.Etiqueta
                                              : (await db.Departamentos.FindAsync(DepartamentoId))?.Nombre);
    }
}
