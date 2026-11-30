using Microsoft.EntityFrameworkCore;
using Sistemas.Core.Domain;
using Sistemas.Core.Services;

namespace Sistemas.Tests;

public class BusquedaTests
{
    [Theory]
    [InlineData("  López   Ana ", "lopez ana")]
    [InlineData("RECEPCIÓN", "recepcion")]
    [InlineData("Pingüino Ñandú", "pinguino nandu")]
    [InlineData(null, "")]
    public void Normaliza_mayusculas_acentos_y_espacios(string? entrada, string esperado) =>
        Assert.Equal(esperado, Busqueda.Normalizar(entrada));

    [Fact]
    public async Task Se_encuentra_sin_importar_mayusculas_ni_acentos()
    {
        using var f = new Fixture();
        var termino = Busqueda.Normalizar("LOPEZ");

        var empleados = await f.Db.Empleados.Where(e => e.TextoBusqueda.Contains(termino)).ToListAsync();
        Assert.Equal("Ana", Assert.Single(empleados).Nombre);

        var deptos = await f.Db.Departamentos.Where(d => d.TextoBusqueda.Contains(Busqueda.Normalizar("recepcion"))).ToListAsync();
        Assert.Single(deptos);
    }

    [Fact]
    public async Task El_texto_de_busqueda_se_actualiza_al_editar()
    {
        using var f = new Fixture();
        var a = await f.CelularAsync("MD00001");
        Assert.Contains("samsung", a.TextoBusqueda);

        await f.Activos.ActualizarAsync(a.Id, new Activo
        {
            AssetTag = "MD00001", TipoActivoId = 1, Marca = "Motorola", Modelo = "G54", Ubicacion = "Almacén",
        });

        var termino = Busqueda.Normalizar("almacen");
        var encontrado = await f.Db.Activos.AsNoTracking().SingleAsync(x => x.TextoBusqueda.Contains(termino));
        Assert.DoesNotContain("samsung", encontrado.TextoBusqueda);
        Assert.Contains("motorola", encontrado.TextoBusqueda);
    }
}

public class RelojEmpresaTests
{
    [Fact]
    public void Hoy_usa_la_zona_de_la_empresa_y_no_la_del_servidor()
    {
        // 1 de diciembre 02:00 UTC = 30 de noviembre 18:00 en Ensenada.
        var zona = TimeZoneInfo.FindSystemTimeZoneById("America/Tijuana");
        var reloj = new RelojConBase(zona, new DateTimeOffset(2026, 12, 1, 2, 0, 0, TimeSpan.Zero));

        Assert.Equal(new DateOnly(2026, 11, 30), reloj.Hoy());
        Assert.Equal(18, reloj.GetLocalNow().Hour);
    }

    /// <summary>RelojEmpresa con la hora UTC fija para la prueba.</summary>
    private sealed class RelojConBase(TimeZoneInfo zona, DateTimeOffset utc) : RelojEmpresa(zona)
    {
        public override DateTimeOffset GetUtcNow() => utc;
    }
}
