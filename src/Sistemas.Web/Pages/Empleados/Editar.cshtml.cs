using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Sistemas.Core.Data;
using Sistemas.Core.Domain;

namespace Sistemas.Web.Pages.Empleados;

public class EditarModel(SistemasDbContext db) : PageModel
{
    [BindProperty] public Empleado Datos { get; set; } = new();
    public bool EsNuevo => Datos.Id == 0;
    public SelectList Departamentos { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (id is not null)
        {
            Datos = await db.Empleados.AsNoTracking().FirstOrDefaultAsync(e => e.Id == id) ?? new();
            if (Datos.Id == 0) return NotFound();
        }
        await CargarListasAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int? id)
    {
        foreach (var k in ModelState.Keys.Where(k => k.StartsWith("Datos.") && k.Count(c => c == '.') > 1).ToList()) ModelState.Remove(k);
        Datos.NumeroEmpleado = Datos.NumeroEmpleado?.Trim() ?? "";
        Datos.Nombre = Datos.Nombre?.Trim() ?? "";
        Datos.ApellidoPaterno = Datos.ApellidoPaterno?.Trim() ?? "";
        if (Datos.NumeroEmpleado.Length == 0) ModelState.AddModelError(string.Empty, "El número de empleado es obligatorio.");
        if (Datos.Nombre.Length == 0 || Datos.ApellidoPaterno.Length == 0) ModelState.AddModelError(string.Empty, "Nombre y apellido paterno son obligatorios.");
        if (await db.Empleados.AnyAsync(e => e.NumeroEmpleado == Datos.NumeroEmpleado && e.Id != (id ?? 0)))
            ModelState.AddModelError(string.Empty, $"Ya existe el empleado número {Datos.NumeroEmpleado}.");

        if (ModelState.IsValid)
        {
            if (id is null) db.Empleados.Add(Datos);
            else
            {
                var e = await db.Empleados.FindAsync(id);
                if (e is null) return NotFound();
                Datos.Id = id.Value;
                var entry = db.Entry(e);
                entry.CurrentValues.SetValues(Datos);
                entry.Property(x => x.CreadoEn).IsModified = false;
                entry.Property(x => x.CreadoPor).IsModified = false;
            }
            await db.SaveChangesAsync();
            TempData["Ok"] = "Empleado guardado.";
            if (!Datos.Activo && await db.Asignaciones.AnyAsync(a => a.EmpleadoId == Datos.Id && a.FechaDevolucion == null))
                TempData["Error"] = "El empleado quedó como baja pero todavía tiene equipo o líneas en su poder. Registra la devolución.";
            return RedirectToPage("Detalle", new { id = Datos.Id });
        }
        Datos.Id = id ?? 0;
        await CargarListasAsync();
        return Page();
    }

    private async Task CargarListasAsync()
    {
        Departamentos = new SelectList(await db.Departamentos.Where(d => d.Activo || d.Id == Datos.DepartamentoId).OrderBy(d => d.Nombre).ToListAsync(), "Id", "Nombre");
    }
}
