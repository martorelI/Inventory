using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sistemas.Core.Data;
using Sistemas.Core.Domain;
using Sistemas.Core.Services;
using Sistemas.Web.Infraestructura;

namespace Sistemas.Web.Pages.Activos;

public class EditarModel(SistemasDbContext db, ActivoService servicio) : PageModel
{
    [BindProperty] public Activo Datos { get; set; } = new();
    public bool EsNuevo => Datos.Id == 0;

    public List<TipoActivo> Tipos { get; private set; } = [];
    public List<string> PropietariosExternos { get; private set; } = [];
    public SelectList Departamentos { get; private set; } = null!;
    public List<string> Ubicaciones { get; private set; } = [];
    public List<string> Marcas { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(int? id, int? tipoId)
    {
        if (id is not null)
        {
            Datos = await db.Activos.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id) ?? new();
            if (Datos.Id == 0) return NotFound();
        }
        else if (tipoId is not null) Datos.TipoActivoId = tipoId.Value;
        await CargarListasAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int? id)
    {
        // Las navegaciones y colecciones no vienen del formulario.
        foreach (var k in ModelState.Keys.Where(k => k.StartsWith("Datos.") && k.Count(c => c == '.') > 1).ToList()) ModelState.Remove(k);
        if (ModelState.IsValid)
        {
            try
            {
                if (id is null)
                {
                    var nuevo = await servicio.CrearAsync(Datos);
                    TempData["Ok"] = "Equipo registrado.";
                    return RedirectToPage("Detalle", new { id = nuevo.Id });
                }
                await servicio.ActualizarAsync(id.Value, Datos);
                TempData["Ok"] = "Cambios guardados.";
                return RedirectToPage("Detalle", new { id });
            }
            catch (ReglaNegocioException ex)
            {
                ModelState.Agregar(ex);
            }
        }
        Datos.Id = id ?? 0;
        await CargarListasAsync();
        return Page();
    }

    private async Task CargarListasAsync()
    {
        Tipos = await db.TiposActivo.Where(t => t.Activo || t.Id == Datos.TipoActivoId).OrderBy(t => t.Categoria).ThenBy(t => t.Nombre).ToListAsync();
        PropietariosExternos = await db.Activos.Where(a => a.PropietarioExterno != null).Select(a => a.PropietarioExterno!).Distinct().OrderBy(p => p).ToListAsync();
        Departamentos = new SelectList(await db.Departamentos.Where(d => d.Activo || d.Id == Datos.DepartamentoPropietarioId).OrderBy(d => d.Nombre).ToListAsync(), "Id", "Nombre");
        Ubicaciones = await db.Activos.Where(a => a.Ubicacion != null).Select(a => a.Ubicacion!).Distinct().OrderBy(u => u).ToListAsync();
        Marcas = await db.Activos.Where(a => a.Marca != null).Select(a => a.Marca!).Distinct().OrderBy(m => m).ToListAsync();
    }
}
