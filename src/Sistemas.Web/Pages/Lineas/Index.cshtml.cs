using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Sistemas.Core.Data;
using Sistemas.Core.Domain;
using Sistemas.Core.Services;

namespace Sistemas.Web.Pages.Lineas;

public enum SituacionLinea { Todas, Libre, Asignada, PlazoVencido }

public class IndexModel(SistemasDbContext db, TimeProvider reloj) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public string? Operador { get; set; }
    [BindProperty(SupportsGet = true)] public EstadoLinea? Estado { get; set; } = EstadoLinea.Activa;
    [BindProperty(SupportsGet = true)] public SituacionLinea Situacion { get; set; }

    public record Fila(LineaMovil Linea, Asignacion? Actual);
    public List<Fila> Filas { get; private set; } = [];
    public List<string> Operadores { get; private set; } = [];
    public DateOnly Hoy { get; private set; }

    public async Task OnGetAsync()
    {
        Hoy = reloj.Hoy();
        Operadores = await db.LineasMoviles.Select(l => l.Operador).Distinct().OrderBy(o => o).ToListAsync();

        var lineas = db.LineasMoviles.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(Q))
        {
            var q = Q.Trim();
            lineas = lineas.Where(l => l.Numero.Contains(q) || l.Iccid!.Contains(q) || l.PlanContratado!.Contains(q) || l.NumeroCuenta!.Contains(q));
        }
        if (!string.IsNullOrWhiteSpace(Operador)) lineas = lineas.Where(l => l.Operador == Operador);
        if (Estado is not null) lineas = lineas.Where(l => l.Estado == Estado);

        var query =
            from l in lineas
            join x in db.Asignaciones.Where(x => x.FechaDevolucion == null) on (int?)l.Id equals x.LineaMovilId into g
            from x in g.DefaultIfEmpty()
            select new { l, x, l.DepartamentoPropietario, Empleado = x!.Empleado, Departamento = x!.Departamento };

        var hoy = Hoy;
        query = Situacion switch
        {
            SituacionLinea.Libre => query.Where(r => r.x == null),
            SituacionLinea.Asignada => query.Where(r => r.x != null),
            SituacionLinea.PlazoVencido => query.Where(r => r.l.FinPlazoForzoso < hoy),
            _ => query,
        };

        Filas = (await query.OrderBy(r => r.l.Numero).ToListAsync()).Select(r =>
        {
            r.l.DepartamentoPropietario = r.DepartamentoPropietario;
            if (r.x is not null) { r.x.Empleado = r.Empleado; r.x.Departamento = r.Departamento; }
            return new Fila(r.l, r.x);
        }).ToList();
    }
}
