using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Sistemas.Core.Data;
using Sistemas.Core.Domain;

namespace Sistemas.Web.Pages.Departamentos;

public class IndexModel(SistemasDbContext db) : PageModel
{
    public record Fila(Departamento Departamento, int Propios, int EnResguardo, int Lineas, int Empleados);
    public List<Fila> Filas { get; private set; } = [];

    public async Task OnGetAsync()
    {
        Filas = (await db.Departamentos.AsNoTracking().OrderBy(d => d.Nombre)
            .Select(d => new
            {
                d,
                propios = db.Activos.Count(a => a.DepartamentoPropietarioId == d.Id && a.Estado != EstadoActivo.Baja),
                resguardo = db.Asignaciones.Count(a => a.DepartamentoId == d.Id && a.FechaDevolucion == null),
                lineas = db.LineasMoviles.Count(l => l.DepartamentoPropietarioId == d.Id && l.Estado != EstadoLinea.Cancelada),
                empleados = db.Empleados.Count(e => e.DepartamentoId == d.Id && e.Activo),
            }).ToListAsync())
            .Select(x => new Fila(x.d, x.propios, x.resguardo, x.lineas, x.empleados)).ToList();
    }
}
