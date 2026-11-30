using Sistemas.Core.Domain;
using Sistemas.Core.Services;

namespace Sistemas.Tests;

public class ActivoTests
{
    [Fact]
    public async Task Normaliza_asset_tag_e_imei()
    {
        using var f = new Fixture();
        var a = await f.Activos.CrearAsync(new Activo { AssetTag = " md00001 ", TipoActivoId = 1, Imei1 = "35-123456-789012-3" });
        Assert.Equal("MD00001", a.AssetTag);
        Assert.Equal("351234567890123", a.Imei1);
    }

    [Fact]
    public async Task Rechaza_asset_tag_o_serie_duplicados()
    {
        using var f = new Fixture();
        await f.Activos.CrearAsync(new Activo { AssetTag = "MD00001", Serie = "ABC", TipoActivoId = 1 });
        await Assert.ThrowsAsync<ReglaNegocioException>(() => f.Activos.CrearAsync(new Activo { AssetTag = "md00001", TipoActivoId = 1 }));
        await Assert.ThrowsAsync<ReglaNegocioException>(() => f.Activos.CrearAsync(new Activo { Serie = "ABC", TipoActivoId = 1 }));
    }

    [Fact]
    public async Task Cambios_de_ubicacion_y_propietario_quedan_en_bitacora()
    {
        using var f = new Fixture();
        var a = await f.LaptopAsync("MD00010");
        var datos = new Activo
        {
            AssetTag = "MD00010", TipoActivoId = 10, Marca = "Dell", Modelo = "Latitude",
            Ubicacion = "Recepción", DepartamentoPropietarioId = f.Recepcion.Id,
        };

        await f.Activos.ActualizarAsync(a.Id, datos);

        var bitacora = await f.Consultas.BitacoraActivoAsync(a.Id);
        Assert.Contains(bitacora, e => e.Detalle == "Ubicación: \"\" → \"Recepción\".");
        Assert.Contains(bitacora, e => e.Detalle == "Departamento propietario: \"\" → \"Recepción\".");
        Assert.DoesNotContain(bitacora, e => e.Detalle.StartsWith("Marca"));
    }

    [Fact]
    public async Task No_se_da_de_baja_un_equipo_entregado()
    {
        using var f = new Fixture();
        var cel = await f.CelularAsync("MD00001");
        await f.ResguardoAsync(f.Ana, ItemEntrega.DeActivo(cel.Id));

        await Assert.ThrowsAsync<ReglaNegocioException>(() => f.Activos.DarDeBajaAsync(cel.Id, "Robo"));
    }

    [Fact]
    public async Task No_se_cambia_el_uso_mientras_esta_entregado()
    {
        using var f = new Fixture();
        var laptop = await f.LaptopAsync("MD00010");
        await f.ResguardoAsync(f.Ana, ItemEntrega.DeActivo(laptop.Id));

        await Assert.ThrowsAsync<ReglaNegocioException>(() => f.Activos.ActualizarAsync(laptop.Id,
            new Activo { AssetTag = "MD00010", TipoActivoId = 10, Uso = UsoActivo.Prestamo }));
    }

    [Fact]
    public void Valor_depreciado_en_linea_recta()
    {
        var a = new Activo { Valor = 10000m, PorcentajeDepreciacionAnual = 25m, FechaAdquisicion = new DateOnly(2024, 1, 1) };
        Assert.Equal(10000m, a.ValorDepreciado(new DateOnly(2024, 1, 1)));
        Assert.InRange(a.ValorDepreciado(new DateOnly(2026, 1, 1))!.Value, 4990m, 5010m);
        Assert.Equal(0m, a.ValorDepreciado(new DateOnly(2030, 1, 1)));
    }

    [Fact]
    public async Task Linea_asignada_no_se_puede_cancelar_y_aparece_libre_al_devolverse()
    {
        using var f = new Fixture();
        var linea = await f.LineaAsync("6461234567");
        var id = (await f.ResguardoAsync(f.Ana, ItemEntrega.DeLinea(linea.Id))).AsignacionesEntregadas[0].Id;

        Assert.Empty(f.Consultas.LineasLibres());
        await Assert.ThrowsAsync<ReglaNegocioException>(() => f.Lineas.CambiarEstadoAsync(linea.Id, EstadoLinea.Cancelada, "Ya no se usa"));

        await f.Asignaciones.DevolverAsync(new NuevaDevolucion([new ItemDevolucion(id)], f.Hoy));
        Assert.Single(f.Consultas.LineasLibres());
    }
}
