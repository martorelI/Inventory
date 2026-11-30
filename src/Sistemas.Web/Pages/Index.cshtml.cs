using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Sistemas.Core.Domain;
using Sistemas.Core.Services;

namespace Sistemas.Web.Pages;

public class IndexModel(ConsultasService consultas) : PageModel
{
    public Resumen Resumen { get; private set; } = null!;
    public List<Asignacion> Vencidos { get; private set; } = [];
    public List<LineaMovil> PlazoVencido { get; private set; } = [];

    public async Task OnGetAsync()
    {
        Resumen = await consultas.ResumenAsync();
        Vencidos = await consultas.PrestamosVencidosAsync();
        PlazoVencido = await consultas.LineasPlazoVencido().OrderBy(l => l.FinPlazoForzoso).Take(10).ToListAsync();
    }
}
