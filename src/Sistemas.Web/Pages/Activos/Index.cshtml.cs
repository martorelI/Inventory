using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sistemas.Core.Data;
using Sistemas.Core.Domain;
using Sistemas.Core.Services;

namespace Sistemas.Web.Pages.Activos;

public enum Situacion { Todos, Disponible, Entregado, Vencido }

public class IndexModel(SistemasDbContext db, TimeProvider reloj) : PageModel
{
    public const int Maximo = 500;

    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public CategoriaActivo? Categoria { get; set; }
    [BindProperty(SupportsGet = true)] public int? TipoId { get; set; }
    [BindProperty(SupportsGet = true)] public UsoActivo? Uso { get; set; }
    [BindProperty(SupportsGet = true)] public OrigenActivo? Origen { get; set; }
    [BindProperty(SupportsGet = true)] public EstadoActivo? Estado { get; set; } = EstadoActivo.Alta;
    [BindProperty(SupportsGet = true)] public int? PropietarioId { get; set; }
    [BindProperty(SupportsGet = true)] public Situacion Situacion { get; set; }

    public record Fila(Activo Activo, Asignacion? Actual);
    public List<Fila> Filas { get; private set; } = [];
    public int Total { get; private set; }
    public SelectList Tipos { get; private set; } = null!;
    public SelectList Departamentos { get; private set; } = null!;
    public DateOnly Hoy { get; private set; }

    public async Task OnGetAsync()
    {
        Hoy = reloj.Hoy();
        Tipos = new SelectList(await db.TiposActivo.OrderBy(t => t.Nombre).ToListAsync(), "Id", "Nombre");
        Departamentos = new SelectList(await db.Departamentos.OrderBy(d => d.Nombre).ToListAsync(), "Id", "Nombre");

        var activos = db.Activos.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(Q))
        {
            var q = Q.Trim();
            activos = activos.Where(a => a.AssetTag!.Contains(q) || a.Serie!.Contains(q) || a.Marca!.Contains(q) ||
                                         a.Modelo!.Contains(q) || a.Imei1!.Contains(q) || a.Imei2!.Contains(q) ||
                                         a.NombreEquipo!.Contains(q) || a.MacAddress!.Contains(q) || a.Ubicacion!.Contains(q) ||
                                         a.NumeroPedimento!.Contains(q) || a.PropietarioExterno!.Contains(q));
        }
        if (Categoria is not null) activos = activos.Where(a => a.TipoActivo!.Categoria == Categoria);
        if (TipoId is not null) activos = activos.Where(a => a.TipoActivoId == TipoId);
        if (Uso is not null) activos = activos.Where(a => a.Uso == Uso);
        if (Origen is not null) activos = activos.Where(a => a.Origen == Origen);
        if (Estado is not null) activos = activos.Where(a => a.Estado == Estado);
        if (PropietarioId == 0) activos = activos.Where(a => a.DepartamentoPropietarioId == null);
        else if (PropietarioId is not null) activos = activos.Where(a => a.DepartamentoPropietarioId == PropietarioId);

        // LEFT JOIN con la asignación activa (como mucho hay una por equipo).
        var query =
            from a in activos
            join x in db.Asignaciones.Where(x => x.FechaDevolucion == null) on (int?)a.Id equals x.ActivoId into g
            from x in g.DefaultIfEmpty()
            select new { a, x, a.TipoActivo, a.DepartamentoPropietario, Empleado = x!.Empleado, Departamento = x!.Departamento };

        var hoy = Hoy;
        query = Situacion switch
        {
            Situacion.Disponible => query.Where(r => r.x == null),
            Situacion.Entregado => query.Where(r => r.x != null),
            Situacion.Vencido => query.Where(r => r.x != null && r.x.Tipo == TipoAsignacion.Prestamo && r.x.FechaCompromiso < hoy),
            _ => query,
        };

        Total = await query.CountAsync();
        var filas = await query.OrderBy(r => r.a.AssetTag ?? r.a.Serie).Take(Maximo).ToListAsync();
        Filas = filas.Select(r =>
        {
            r.a.TipoActivo = r.TipoActivo;
            r.a.DepartamentoPropietario = r.DepartamentoPropietario;
            if (r.x is not null) { r.x.Empleado = r.Empleado; r.x.Departamento = r.Departamento; }
            return new Fila(r.a, r.x);
        }).ToList();
    }
}
