using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Sistemas.Core.Data;
using Sistemas.Core.Domain;
using Sistemas.Core.Services;
using Sistemas.Web.Infraestructura;

namespace Sistemas.Web.Pages.Responsivas;

public class VerModel(SistemasDbContext db, IUsuarioActual usuario, TimeProvider reloj, IOptions<OpcionesResponsiva> opciones) : PageModel
{
    private const long TamanoMaximo = 10 * 1024 * 1024;
    private static readonly string[] TiposPermitidos = ["application/pdf", "image/jpeg", "image/png"];

    public Responsiva Responsiva { get; private set; } = null!;
    public OpcionesResponsiva Opciones => opciones.Value;
    public string Empresa => string.IsNullOrWhiteSpace(opciones.Value.Empresa) ? "la empresa" : opciones.Value.Empresa;
    public bool IncluyeMovil { get; private set; }
    public DateOnly? Compromiso { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var r = await db.Responsivas.AsNoTracking()
            .Include(x => x.Empleado)
            .Include(x => x.Departamento)
            .Include(x => x.AsignacionesEntregadas).ThenInclude(a => a.Activo).ThenInclude(a => a!.TipoActivo)
            .Include(x => x.AsignacionesEntregadas).ThenInclude(a => a.LineaMovil)
            .Include(x => x.AsignacionesDevueltas).ThenInclude(a => a.Activo).ThenInclude(a => a!.TipoActivo)
            .Include(x => x.AsignacionesDevueltas).ThenInclude(a => a.LineaMovil)
            .Include(x => x.AsignacionesDevueltas).ThenInclude(a => a.ResponsivaEntrega)
            .AsSplitQuery()
            .FirstOrDefaultAsync(x => x.Id == id);
        if (r is null) return NotFound();
        Responsiva = r;
        var articulos = r.Articulos;
        IncluyeMovil = articulos.Any(a => a.LineaMovilId is not null || a.Activo?.TipoActivo?.Categoria == CategoriaActivo.Movil);
        Compromiso = articulos.Where(a => a.Tipo == TipoAsignacion.Prestamo).Max(a => a.FechaCompromiso);
        return Page();
    }

    public async Task<IActionResult> OnPostSubirAsync(int id, IFormFile? archivo)
    {
        var r = await db.Responsivas.FindAsync(id);
        if (r is null) return NotFound();
        if (archivo is null || archivo.Length == 0) TempData["Error"] = "Selecciona un archivo.";
        else if (archivo.Length > TamanoMaximo) TempData["Error"] = "El archivo excede 10 MB.";
        else if (!TiposPermitidos.Contains(archivo.ContentType)) TempData["Error"] = "Solo se aceptan PDF, JPG o PNG.";
        else
        {
            using var ms = new MemoryStream();
            await archivo.CopyToAsync(ms);
            var doc = new Documento
            {
                NombreArchivo = Path.GetFileName(archivo.FileName),
                ContentType = archivo.ContentType,
                Contenido = ms.ToArray(),
                SubidoEn = reloj.GetLocalNow().DateTime,
                SubidoPor = usuario.Nombre,
            };
            r.DocumentoFirmado = doc;
            await db.SaveChangesAsync();
            TempData["Ok"] = "Carta firmada guardada.";
        }
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnGetArchivoAsync(int id)
    {
        var doc = await db.Responsivas.Where(r => r.Id == id).Select(r => r.DocumentoFirmado).FirstOrDefaultAsync();
        if (doc is null) return NotFound();
        return File(doc.Contenido, doc.ContentType, doc.NombreArchivo);
    }
}
