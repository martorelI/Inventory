using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Sistemas.Core.Data;
using Sistemas.Core.Domain;
using Sistemas.Core.Services;

namespace Sistemas.Web.Pages.Empleados;

public class DetalleModel(SistemasDbContext db, ConsultasService consultas) : PageModel
{
    public Empleado Empleado { get; private set; } = null!;
    public List<Asignacion> Historial { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var e = await db.Empleados.AsNoTracking().Include(x => x.Departamento).FirstOrDefaultAsync(x => x.Id == id);
        if (e is null) return NotFound();
        Empleado = e;
        Historial = await consultas.HistorialEmpleadoAsync(id);
        return Page();
    }
}
