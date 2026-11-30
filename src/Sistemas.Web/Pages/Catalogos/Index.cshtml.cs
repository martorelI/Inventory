using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Sistemas.Core.Data;
using Sistemas.Core.Domain;

namespace Sistemas.Web.Pages.Catalogos;

/// <summary>Departamentos y tipos de equipo. Solo administradores.</summary>
public class IndexModel(SistemasDbContext db) : PageModel
{
    public List<Departamento> Departamentos { get; private set; } = [];
    public List<TipoActivo> Tipos { get; private set; } = [];

    public async Task OnGetAsync()
    {
        Departamentos = await db.Departamentos.OrderBy(d => d.Nombre).ToListAsync();
        Tipos = await db.TiposActivo.OrderBy(t => t.Categoria).ThenBy(t => t.Nombre).ToListAsync();
    }

    public async Task<IActionResult> OnPostDepartamentoAsync(string nombre)
    {
        nombre = nombre?.Trim() ?? "";
        if (nombre.Length == 0 || await db.Departamentos.AnyAsync(d => d.TextoBusqueda == Busqueda.Normalizar(nombre))) return Error("Nombre vacío o repetido.");
        db.Departamentos.Add(new Departamento { Nombre = nombre });
        return await Guardar("Departamento agregado.");
    }

    public async Task<IActionResult> OnPostTipoAsync(string nombre, CategoriaActivo categoria)
    {
        nombre = nombre?.Trim() ?? "";
        if (nombre.Length == 0 || await db.TiposActivo.AnyAsync(t => t.Nombre.ToLower() == nombre.ToLower())) return Error("Nombre vacío o repetido.");
        // Los Id de los tipos iniciales están fijos (HasData); los nuevos toman el siguiente libre a partir de 100.
        var id = Math.Max(100, (await db.TiposActivo.MaxAsync(t => (int?)t.Id) ?? 0) + 1);
        db.TiposActivo.Add(new TipoActivo { Id = id, Nombre = nombre, Categoria = categoria });
        return await Guardar("Tipo agregado.");
    }

    public async Task<IActionResult> OnPostRenombrarAsync(string catalogo, int id, string nombre)
    {
        nombre = nombre?.Trim() ?? "";
        if (nombre.Length == 0) return Error("El nombre no puede quedar vacío.");
        switch (catalogo)
        {
            case "departamento": (await db.Departamentos.FindAsync(id))!.Nombre = nombre; break;
            case "tipo": (await db.TiposActivo.FindAsync(id))!.Nombre = nombre; break;
        }
        return await Guardar("Nombre actualizado.");
    }

    public async Task<IActionResult> OnPostActivarAsync(string catalogo, int id)
    {
        switch (catalogo)
        {
            case "departamento": { var d = (await db.Departamentos.FindAsync(id))!; d.Activo = !d.Activo; break; }
            case "tipo": { var t = (await db.TiposActivo.FindAsync(id))!; t.Activo = !t.Activo; break; }
        }
        return await Guardar("Actualizado.");
    }

    private async Task<IActionResult> Guardar(string ok)
    {
        try
        {
            await db.SaveChangesAsync();
            TempData["Ok"] = ok;
        }
        catch (DbUpdateException)
        {
            TempData["Error"] = "No se pudo guardar: el nombre ya existe.";
        }
        return RedirectToPage();
    }

    private IActionResult Error(string mensaje)
    {
        TempData["Error"] = mensaje;
        return RedirectToPage();
    }
}
