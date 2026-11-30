using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sistemas.Core.Data;
using Sistemas.Core.Domain;

namespace Sistemas.Web.Pages.Empleados;

public class IndexModel(SistemasDbContext db) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public int? DepartamentoId { get; set; }
    [BindProperty(SupportsGet = true)] public bool IncluirBajas { get; set; }
    [BindProperty(SupportsGet = true)] public bool SoloConEquipo { get; set; }

    public record Fila(Empleado Empleado, int Articulos);
    public List<Fila> Filas { get; private set; } = [];
    public SelectList Departamentos { get; private set; } = null!;

    public async Task OnGetAsync()
    {
        Departamentos = new SelectList(await db.Departamentos.OrderBy(d => d.Nombre).ToListAsync(), "Id", "Nombre");
        var q = db.Empleados.AsNoTracking().Include(e => e.Departamento).AsQueryable();
        if (!IncluirBajas) q = q.Where(e => e.Activo);
        if (DepartamentoId is not null) q = q.Where(e => e.DepartamentoId == DepartamentoId);
        if (!string.IsNullOrWhiteSpace(Q))
        {
            var t = Q.Trim();
            q = q.Where(e => e.NumeroEmpleado.Contains(t) || e.Nombre.Contains(t) || e.ApellidoPaterno.Contains(t) ||
                             e.ApellidoMaterno!.Contains(t) || e.CorreoLaboral!.Contains(t));
        }
        var filas = await q.Select(e => new
        {
            e,
            n = db.Asignaciones.Count(a => a.EmpleadoId == e.Id && a.FechaDevolucion == null),
        }).Where(r => !SoloConEquipo || r.n > 0).OrderBy(r => r.e.ApellidoPaterno).ThenBy(r => r.e.Nombre).Take(500).ToListAsync();
        Filas = filas.Select(r => new Fila(r.e, r.n)).ToList();
    }
}
