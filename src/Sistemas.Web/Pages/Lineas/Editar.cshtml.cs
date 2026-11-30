using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sistemas.Core.Data;
using Sistemas.Core.Domain;
using Sistemas.Core.Services;
using Sistemas.Web.Infraestructura;

namespace Sistemas.Web.Pages.Lineas;

public class EditarModel(SistemasDbContext db, LineaService servicio) : PageModel
{
    /// <summary>Valores de la lista "Operadores" de FileMaker; se agregan los que ya existan en la BD.</summary>
    private static readonly string[] OperadoresBase = ["Telcel", "AT&T", "Verizon"];

    [BindProperty] public LineaMovil Datos { get; set; } = new();
    public bool EsNuevo => Datos.Id == 0;
    public List<string> Operadores { get; private set; } = [];
    public SelectList Departamentos { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (id is not null)
        {
            Datos = await db.LineasMoviles.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id) ?? new();
            if (Datos.Id == 0) return NotFound();
        }
        await CargarListasAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int? id)
    {
        foreach (var k in ModelState.Keys.Where(k => k.StartsWith("Datos.") && k.Count(c => c == '.') > 1).ToList()) ModelState.Remove(k);
        if (ModelState.IsValid)
        {
            try
            {
                if (id is null)
                {
                    var nueva = await servicio.CrearAsync(Datos);
                    TempData["Ok"] = "Línea registrada.";
                    return RedirectToPage("Detalle", new { id = nueva.Id });
                }
                await servicio.ActualizarAsync(id.Value, Datos);
                TempData["Ok"] = "Cambios guardados.";
                return RedirectToPage("Detalle", new { id });
            }
            catch (ReglaNegocioException ex) { ModelState.Agregar(ex); }
        }
        Datos.Id = id ?? 0;
        await CargarListasAsync();
        return Page();
    }

    private async Task CargarListasAsync()
    {
        Operadores = OperadoresBase.Union(await db.LineasMoviles.Select(l => l.Operador).Distinct().ToListAsync()).Order().ToList();
        Departamentos = new SelectList(await db.Departamentos.OrderBy(d => d.Nombre).ToListAsync(), "Id", "Nombre");
    }
}
