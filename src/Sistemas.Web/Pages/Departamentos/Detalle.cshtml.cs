using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Sistemas.Core.Data;
using Sistemas.Core.Domain;
using Sistemas.Core.Services;

namespace Sistemas.Web.Pages.Departamentos;

public class DetalleModel(SistemasDbContext db, ConsultasService consultas) : PageModel
{
    public Departamento Departamento { get; private set; } = null!;
    public record Propio(Activo Activo, Asignacion? Actual);
    public List<Propio> Propios { get; private set; } = [];
    public List<Asignacion> EnResguardo { get; private set; } = [];
    public List<Asignacion> EnPoderDeEmpleados { get; private set; } = [];
    public List<LineaMovil> Lineas { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var d = await db.Departamentos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (d is null) return NotFound();
        Departamento = d;

        var activas = await consultas.AsignacionesActivas()
            .Where(a => a.Activo!.DepartamentoPropietarioId == id || a.DepartamentoId == id || a.Empleado!.DepartamentoId == id)
            .ToListAsync();
        var propios = await db.Activos.AsNoTracking().Include(a => a.TipoActivo)
            .Where(a => a.DepartamentoPropietarioId == id && a.Estado != EstadoActivo.Baja)
            .OrderBy(a => a.TipoActivo!.Nombre).ThenBy(a => a.AssetTag).ToListAsync();
        Propios = propios.Select(a => new Propio(a, activas.FirstOrDefault(x => x.ActivoId == a.Id))).ToList();
        EnResguardo = activas.Where(a => a.DepartamentoId == id).ToList();
        EnPoderDeEmpleados = activas.Where(a => a.Empleado?.DepartamentoId == id).ToList();
        Lineas = await db.LineasMoviles.AsNoTracking().Where(l => l.DepartamentoPropietarioId == id && l.Estado != EstadoLinea.Cancelada)
            .OrderBy(l => l.Numero).ToListAsync();
        return Page();
    }
}
