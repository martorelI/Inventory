using Microsoft.EntityFrameworkCore;
using Sistemas.Core.Domain;
using Sistemas.Core.Services;

namespace Sistemas.Tests;

/// <summary>Equipo propiedad de otra empresa, ingresado por importación temporal.</summary>
public class ExternoTests
{
    private static Activo Externo(string tag, string? propietario = "Cliente USA Inc.", string? pedimento = "26 40 3456 6001234") => new()
    {
        AssetTag = tag, TipoActivoId = 10, Marca = "HP", Modelo = "EliteBook",
        Origen = OrigenActivo.Externo, PropietarioExterno = propietario, NumeroPedimento = pedimento,
        FechaPedimento = new DateOnly(2026, 1, 15),
    };

    [Fact]
    public async Task Externo_requiere_empresa_duena_y_normaliza_el_pedimento()
    {
        using var f = new Fixture();
        await Assert.ThrowsAsync<ReglaNegocioException>(() => f.Activos.CrearAsync(Externo("EXT1", propietario: " ")));

        var a = await f.Activos.CrearAsync(Externo("EXT1"));
        Assert.Equal("264034566001234", a.NumeroPedimento);
        Assert.Equal("26 40 3456 6001234", a.PedimentoConFormato);
    }

    [Fact]
    public async Task Pedimento_con_longitud_incorrecta_se_rechaza()
    {
        using var f = new Fixture();
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => f.Activos.CrearAsync(Externo("EXT1", pedimento: "12345")));
        Assert.Contains("15 dígitos", ex.Message);
    }

    [Fact]
    public async Task Equipo_propio_no_guarda_datos_de_importacion()
    {
        using var f = new Fixture();
        var datos = Externo("MD1");
        datos.Origen = OrigenActivo.Propio;
        var a = await f.Activos.CrearAsync(datos);
        Assert.Null(a.PropietarioExterno);
        Assert.Null(a.NumeroPedimento);
    }

    [Fact]
    public async Task Externo_se_asigna_igual_que_el_propio()
    {
        using var f = new Fixture();
        var a = await f.Activos.CrearAsync(Externo("EXT1"));
        await f.ResguardoAsync(f.Ana, ItemEntrega.DeActivo(a.Id));
        Assert.Single(await f.Consultas.AsignacionesActivas().ToListAsync());
    }

    [Fact]
    public async Task Retorno_solo_para_externos_y_sin_asignacion_activa()
    {
        using var f = new Fixture();
        var propio = await f.LaptopAsync("MD1");
        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            f.Activos.CambiarEstadoAsync(propio.Id, EstadoActivo.Retornado, "No aplica"));

        var ext = await f.Activos.CrearAsync(Externo("EXT1"));
        var id = (await f.ResguardoAsync(f.Ana, ItemEntrega.DeActivo(ext.Id))).AsignacionesEntregadas[0].Id;
        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            f.Activos.CambiarEstadoAsync(ext.Id, EstadoActivo.Retornado, "Pedimento de retorno 26 40 3456 6009999"));

        await f.Asignaciones.DevolverAsync(new NuevaDevolucion([new ItemDevolucion(id)], f.Hoy));
        await f.Activos.CambiarEstadoAsync(ext.Id, EstadoActivo.Retornado, "Pedimento de retorno 26 40 3456 6009999");

        Assert.Empty(f.Consultas.ExternosEnPlanta());
        Assert.Contains(await f.Consultas.BitacoraActivoAsync(ext.Id), e => e.Tipo == TipoEvento.Retorno);
        // Un equipo retornado ya no puede entregarse.
        await Assert.ThrowsAsync<ReglaNegocioException>(() => f.ResguardoAsync(f.Luis, ItemEntrega.DeActivo(ext.Id)));
    }

    [Fact]
    public async Task Cambio_de_origen_queda_en_bitacora()
    {
        using var f = new Fixture();
        var a = await f.Activos.CrearAsync(Externo("EXT1"));
        var datos = Externo("EXT1");
        datos.Origen = OrigenActivo.Propio; // p. ej. la empresa lo compró al cliente

        await f.Activos.ActualizarAsync(a.Id, datos);

        var bitacora = await f.Consultas.BitacoraActivoAsync(a.Id);
        Assert.Contains(bitacora, e => e.Detalle == "Origen: \"Externo (importación temporal)\" → \"Propio\".");
        Assert.Contains(bitacora, e => e.Detalle.StartsWith("Pedimento: \"264034566001234\" → \"\""));
    }
}
