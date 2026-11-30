using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Sistemas.Core.Data;
using Sistemas.Core.Domain;
using Sistemas.Core.Services;
using Sistemas.Web.Infraestructura;

namespace Sistemas.Web.Pages.Asignaciones;

public class NuevaModel(SistemasDbContext db, ConsultasService consultas, AsignacionService servicio, TimeProvider reloj) : PageModel
{
    [BindProperty] public TipoAsignacion Tipo { get; set; } = TipoAsignacion.Resguardo;
    [BindProperty] public string Para { get; set; } = "Empleado";
    [BindProperty] public int? EmpleadoId { get; set; }
    [BindProperty] public int? DepartamentoId { get; set; }
    [BindProperty] public DateOnly Fecha { get; set; }
    [BindProperty] public DateOnly? FechaCompromiso { get; set; }
    [BindProperty] public string? Observaciones { get; set; }
    [BindProperty] public List<int> ActivoIds { get; set; } = [];
    /// <summary>Accesorios por equipo; se leen del formulario como Accesorios[id].</summary>
    public Dictionary<int, string?> Accesorios { get; set; } = [];
    [BindProperty] public List<int> LineaIds { get; set; } = [];

    public List<Empleado> Empleados { get; private set; } = [];
    public List<Departamento> Departamentos { get; private set; } = [];
    public List<Activo> ActivosDisponibles { get; private set; } = [];
    public List<LineaMovil> LineasLibres { get; private set; } = [];

    public async Task OnGetAsync(int? activoId, int? lineaId, int? empleadoId, int? departamentoId)
    {
        Fecha = reloj.Hoy();
        if (activoId is not null)
        {
            ActivoIds.Add(activoId.Value);
            var a = await db.Activos.FindAsync(activoId);
            if (a is not null)
            {
                Accesorios[a.Id] = a.AccesoriosOriginales;
                if (a.Uso == UsoActivo.Prestamo) { Tipo = TipoAsignacion.Prestamo; FechaCompromiso = Fecha.AddDays(7); }
            }
        }
        if (lineaId is not null) LineaIds.Add(lineaId.Value);
        if (departamentoId is not null) { Para = "Departamento"; DepartamentoId = departamentoId; }
        EmpleadoId = empleadoId;
        await CargarListasAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        foreach (var id in ActivoIds) Accesorios[id] = Request.Form[$"Accesorios[{id}]"].FirstOrDefault();
        var items = ActivoIds.Select(id => ItemEntrega.DeActivo(id, Accesorios.GetValueOrDefault(id)))
            .Concat(LineaIds.Select(ItemEntrega.DeLinea)).ToList();
        var cmd = new NuevaAsignacion(
            Tipo,
            Para == "Empleado" ? EmpleadoId : null,
            Para == "Departamento" ? DepartamentoId : null,
            items, Fecha,
            Tipo == TipoAsignacion.Prestamo ? FechaCompromiso : null,
            Observaciones);
        try
        {
            var r = await servicio.AsignarAsync(cmd);
            TempData["Ok"] = $"Entrega registrada con folio {r.Folio}. Imprime la responsiva para firma.";
            return RedirectToPage("/Responsivas/Ver", new { id = r.Id });
        }
        catch (ReglaNegocioException ex)
        {
            ModelState.Agregar(ex);
            await CargarListasAsync();
            return Page();
        }
    }

    private async Task CargarListasAsync()
    {
        Empleados = await db.Empleados.AsNoTracking().Include(e => e.Departamento).Where(e => e.Activo)
            .OrderBy(e => e.ApellidoPaterno).ThenBy(e => e.Nombre).ToListAsync();
        Departamentos = await db.Departamentos.AsNoTracking().Where(d => d.Activo).OrderBy(d => d.Nombre).ToListAsync();
        ActivosDisponibles = await consultas.ActivosDisponibles().Include(a => a.DepartamentoPropietario)
            .OrderBy(a => a.TipoActivo!.Categoria).ThenBy(a => a.AssetTag).ToListAsync();
        LineasLibres = await consultas.LineasLibres().OrderBy(l => l.Numero).ToListAsync();
        // Los preseleccionados primero.
        ActivosDisponibles = ActivosDisponibles.OrderByDescending(a => ActivoIds.Contains(a.Id)).ToList();
        LineasLibres = LineasLibres.OrderByDescending(l => LineaIds.Contains(l.Id)).ToList();
    }
}
