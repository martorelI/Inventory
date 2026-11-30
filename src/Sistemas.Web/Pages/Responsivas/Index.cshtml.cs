using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Sistemas.Core.Data;
using Sistemas.Core.Domain;

namespace Sistemas.Web.Pages.Responsivas;

public class IndexModel(SistemasDbContext db) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public bool SinFirmar { get; set; }

    public record Fila(Responsiva Responsiva, int Articulos);
    public List<Fila> Filas { get; private set; } = [];

    public async Task OnGetAsync()
    {
        var q = db.Responsivas.AsNoTracking().Include(r => r.Empleado).Include(r => r.Departamento).AsQueryable();
        if (SinFirmar) q = q.Where(r => r.DocumentoFirmadoId == null);
        if (!string.IsNullOrWhiteSpace(Q))
        {
            var t = Q.Trim();
            var normalizado = Busqueda.Normalizar(t);
            q = int.TryParse(t, out var folio)
                ? q.Where(r => r.Folio == folio || r.Empleado!.NumeroEmpleado == t)
                : q.Where(r => r.Empleado!.TextoBusqueda.Contains(normalizado) || r.Departamento!.TextoBusqueda.Contains(normalizado));
        }
        Filas = (await q.OrderByDescending(r => r.Folio).Take(300)
                .Select(r => new { r, n = r.Tipo == TipoResponsiva.Entrega ? r.AsignacionesEntregadas.Count : r.AsignacionesDevueltas.Count })
                .ToListAsync())
            .Select(x => new Fila(x.r, x.n)).ToList();
    }
}
