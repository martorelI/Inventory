using Microsoft.EntityFrameworkCore;
using Sistemas.Core.Domain;
using Sistemas.Core.Services;

namespace Sistemas.Tests;

public class AsignacionTests
{
    [Fact]
    public async Task Entrega_de_celular_y_linea_crea_una_responsiva_con_dos_articulos()
    {
        using var f = new Fixture();
        var cel = await f.CelularAsync("MD00001");
        var linea = await f.LineaAsync("646 123 4567");

        var r = await f.ResguardoAsync(f.Ana, ItemEntrega.DeActivo(cel.Id, "Cargador, funda"), ItemEntrega.DeLinea(linea.Id));

        Assert.Equal(1, r.Folio);
        Assert.Equal(TipoResponsiva.Entrega, r.Tipo);
        var activas = await f.Consultas.AsignacionesActivas().ToListAsync();
        Assert.Equal(2, activas.Count);
        Assert.All(activas, a => Assert.Equal(f.Ana.Id, a.EmpleadoId));
        Assert.Equal("Cargador, funda", activas.Single(a => a.ActivoId == cel.Id).AccesoriosEntregados);
        Assert.Equal("tecnico1", activas[0].AsignadoPor);
        Assert.Contains(await f.Consultas.BitacoraActivoAsync(cel.Id), e => e.Tipo == TipoEvento.Asignacion);
    }

    [Fact]
    public async Task No_permite_asignar_un_equipo_que_ya_esta_entregado()
    {
        using var f = new Fixture();
        var cel = await f.CelularAsync("MD00001");
        await f.ResguardoAsync(f.Ana, ItemEntrega.DeActivo(cel.Id));

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => f.ResguardoAsync(f.Luis, ItemEntrega.DeActivo(cel.Id)));
        Assert.Contains("ya está asignado a López Ana - 100", ex.Message);
    }

    [Fact]
    public async Task No_permite_asignar_una_linea_que_ya_esta_entregada()
    {
        using var f = new Fixture();
        var linea = await f.LineaAsync("6461234567");
        await f.ResguardoAsync(f.Ana, ItemEntrega.DeLinea(linea.Id));

        await Assert.ThrowsAsync<ReglaNegocioException>(() => f.ResguardoAsync(f.Luis, ItemEntrega.DeLinea(linea.Id)));
    }

    [Fact]
    public async Task La_base_de_datos_impide_dos_asignaciones_activas_aunque_se_salte_el_servicio()
    {
        using var f = new Fixture();
        var cel = await f.CelularAsync("MD00001");
        var r = await f.ResguardoAsync(f.Ana, ItemEntrega.DeActivo(cel.Id));

        f.Db.Asignaciones.Add(new Asignacion
        {
            Tipo = TipoAsignacion.Resguardo, ActivoId = cel.Id, EmpleadoId = f.Luis.Id,
            ResponsivaEntregaId = r.Id, FechaAsignacion = f.Hoy, AsignadoPor = "x",
        });
        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => f.Db.SaveChangesAsync());
        Assert.Contains("UNIQUE", ex.InnerException!.Message);
    }

    [Fact]
    public async Task Prestamo_requiere_fecha_compromiso_valida()
    {
        using var f = new Fixture();
        var laptop = await f.LaptopAsync("MD00010", UsoActivo.Prestamo);
        var items = new[] { ItemEntrega.DeActivo(laptop.Id) };

        var sinFecha = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            f.Asignaciones.AsignarAsync(new NuevaAsignacion(TipoAsignacion.Prestamo, f.Ana.Id, null, items, f.Hoy)));
        Assert.Contains("fecha compromiso", sinFecha.Message);

        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            f.Asignaciones.AsignarAsync(new NuevaAsignacion(TipoAsignacion.Prestamo, f.Ana.Id, null, items, f.Hoy, f.Hoy.AddDays(-1))));

        var r = await f.Asignaciones.AsignarAsync(new NuevaAsignacion(TipoAsignacion.Prestamo, f.Ana.Id, null, items, f.Hoy, f.Hoy.AddDays(7)));
        Assert.Equal(f.Hoy.AddDays(7), r.AsignacionesEntregadas.Single().FechaCompromiso);
    }

    [Fact]
    public async Task Equipo_del_pool_de_prestamo_no_se_puede_dar_en_resguardo()
    {
        using var f = new Fixture();
        var laptop = await f.LaptopAsync("MD00010", UsoActivo.Prestamo);

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => f.ResguardoAsync(f.Ana, ItemEntrega.DeActivo(laptop.Id)));
        Assert.Contains("préstamo temporal", ex.Message);
    }

    [Fact]
    public async Task Equipo_de_uso_asignacion_tambien_se_puede_prestar()
    {
        using var f = new Fixture();
        var laptop = await f.LaptopAsync("MD00011");
        var r = await f.Asignaciones.AsignarAsync(new NuevaAsignacion(
            TipoAsignacion.Prestamo, f.Ana.Id, null, [ItemEntrega.DeActivo(laptop.Id)], f.Hoy, f.Hoy.AddDays(3)));
        Assert.Single(r.AsignacionesEntregadas);
    }

    [Fact]
    public async Task Se_puede_entregar_a_un_departamento_en_lugar_de_a_un_empleado()
    {
        using var f = new Fixture();
        var pc = await f.LaptopAsync("MD00020", propietario: f.Recepcion);

        await f.Asignaciones.AsignarAsync(new NuevaAsignacion(
            TipoAsignacion.Resguardo, null, f.Recepcion.Id, [ItemEntrega.DeActivo(pc.Id)], f.Hoy));

        var historial = await f.Consultas.HistorialDepartamentoAsync(f.Recepcion.Id);
        Assert.Equal("Depto. Recepción", historial.Single().Poseedor);
    }

    [Fact]
    public async Task Requiere_exactamente_un_poseedor()
    {
        using var f = new Fixture();
        var cel = await f.CelularAsync("MD00001");
        var items = new[] { ItemEntrega.DeActivo(cel.Id) };

        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            f.Asignaciones.AsignarAsync(new NuevaAsignacion(TipoAsignacion.Resguardo, null, null, items, f.Hoy)));
        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            f.Asignaciones.AsignarAsync(new NuevaAsignacion(TipoAsignacion.Resguardo, f.Ana.Id, f.Ventas.Id, items, f.Hoy)));
    }

    [Fact]
    public async Task No_se_asigna_a_empleado_dado_de_baja_ni_equipo_en_baja()
    {
        using var f = new Fixture();
        var cel = await f.CelularAsync("MD00001");
        var cel2 = await f.CelularAsync("MD00002");
        await f.Activos.DarDeBajaAsync(cel2.Id, "Pantalla rota");
        f.Luis.Activo = false;
        await f.Db.SaveChangesAsync();

        await Assert.ThrowsAsync<ReglaNegocioException>(() => f.ResguardoAsync(f.Luis, ItemEntrega.DeActivo(cel.Id)));
        await Assert.ThrowsAsync<ReglaNegocioException>(() => f.ResguardoAsync(f.Ana, ItemEntrega.DeActivo(cel2.Id)));
    }

    [Fact]
    public async Task Fecha_de_asignacion_futura_se_rechaza()
    {
        using var f = new Fixture();
        var cel = await f.CelularAsync("MD00001");
        await Assert.ThrowsAsync<ReglaNegocioException>(() => f.Asignaciones.AsignarAsync(
            new NuevaAsignacion(TipoAsignacion.Resguardo, f.Ana.Id, null, [ItemEntrega.DeActivo(cel.Id)], f.Hoy.AddDays(1))));
    }

    [Fact]
    public async Task Los_folios_son_consecutivos_entre_entregas_y_devoluciones()
    {
        using var f = new Fixture();
        var cel = await f.CelularAsync("MD00001");
        var r1 = await f.ResguardoAsync(f.Ana, ItemEntrega.DeActivo(cel.Id));
        var r2 = await f.Asignaciones.DevolverAsync(new NuevaDevolucion([new ItemDevolucion(r1.AsignacionesEntregadas[0].Id)], f.Hoy));
        var r3 = await f.ResguardoAsync(f.Luis, ItemEntrega.DeActivo(cel.Id));
        Assert.Equal([1, 2, 3], new[] { r1.Folio, r2.Folio, r3.Folio });
    }
}
