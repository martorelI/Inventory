using Microsoft.EntityFrameworkCore;
using Sistemas.Core.Domain;
using Sistemas.Core.Services;

namespace Sistemas.Tests;

public class DevolucionTests
{
    [Fact]
    public async Task Devolucion_libera_el_equipo_y_conserva_el_historial()
    {
        using var f = new Fixture();
        var cel = await f.CelularAsync("MD00001");
        var entrega = await f.ResguardoAsync(f.Ana, ItemEntrega.DeActivo(cel.Id, "Cargador"));
        var asignacionId = entrega.AsignacionesEntregadas[0].Id;

        f.Usuario.Nombre = "tecnico2";
        var dev = await f.Asignaciones.DevolverAsync(new NuevaDevolucion([new ItemDevolucion(asignacionId)], f.Hoy, "Sin daños"));
        await f.ResguardoAsync(f.Luis, ItemEntrega.DeActivo(cel.Id));

        Assert.Equal(TipoResponsiva.Devolucion, dev.Tipo);
        var historial = await f.Consultas.HistorialActivoAsync(cel.Id);
        Assert.Equal(2, historial.Count);
        var primera = historial.Single(a => a.EmpleadoId == f.Ana.Id);
        Assert.Equal(f.Hoy, primera.FechaDevolucion);
        Assert.Equal("Cargador", primera.AccesoriosDevueltos); // por defecto, lo mismo que se entregó
        Assert.Equal("tecnico2", primera.RecibidoPor);
        Assert.Null(historial.Single(a => a.EmpleadoId == f.Luis.Id).FechaDevolucion);
    }

    [Fact]
    public async Task Se_puede_devolver_solo_el_celular_y_conservar_la_linea()
    {
        using var f = new Fixture();
        var cel = await f.CelularAsync("MD00001");
        var linea = await f.LineaAsync("6461234567");
        var entrega = await f.ResguardoAsync(f.Ana, ItemEntrega.DeActivo(cel.Id), ItemEntrega.DeLinea(linea.Id));
        var asigCel = entrega.AsignacionesEntregadas.Single(a => a.ActivoId == cel.Id);

        await f.Asignaciones.DevolverAsync(new NuevaDevolucion([new ItemDevolucion(asigCel.Id, Condicion: "Pantalla estrellada")], f.Hoy));

        var activas = await f.Consultas.AsignacionesActivas().ToListAsync();
        Assert.Equal(linea.Id, activas.Single().LineaMovilId);
    }

    [Fact]
    public async Task Fecha_de_devolucion_anterior_a_la_asignacion_se_rechaza()
    {
        using var f = new Fixture();
        var cel = await f.CelularAsync("MD00001");
        var entrega = await f.ResguardoAsync(f.Ana, ItemEntrega.DeActivo(cel.Id));

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => f.Asignaciones.DevolverAsync(
            new NuevaDevolucion([new ItemDevolucion(entrega.AsignacionesEntregadas[0].Id)], f.Hoy.AddDays(-1))));
        Assert.Contains("anterior a la asignación", ex.Message);
    }

    [Fact]
    public async Task No_se_puede_devolver_dos_veces()
    {
        using var f = new Fixture();
        var cel = await f.CelularAsync("MD00001");
        var id = (await f.ResguardoAsync(f.Ana, ItemEntrega.DeActivo(cel.Id))).AsignacionesEntregadas[0].Id;
        await f.Asignaciones.DevolverAsync(new NuevaDevolucion([new ItemDevolucion(id)], f.Hoy));

        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            f.Asignaciones.DevolverAsync(new NuevaDevolucion([new ItemDevolucion(id)], f.Hoy)));
    }

    [Fact]
    public async Task Una_devolucion_no_mezcla_poseedores()
    {
        using var f = new Fixture();
        var a = (await f.ResguardoAsync(f.Ana, ItemEntrega.DeActivo((await f.CelularAsync("MD1")).Id))).AsignacionesEntregadas[0].Id;
        var b = (await f.ResguardoAsync(f.Luis, ItemEntrega.DeActivo((await f.CelularAsync("MD2")).Id))).AsignacionesEntregadas[0].Id;

        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            f.Asignaciones.DevolverAsync(new NuevaDevolucion([new ItemDevolucion(a), new ItemDevolucion(b)], f.Hoy)));
    }

    [Fact]
    public async Task Prestamos_vencidos_y_devolucion_tardia_quedan_registrados()
    {
        using var f = new Fixture();
        var laptop = await f.LaptopAsync("MD00010", UsoActivo.Prestamo);
        var entrega = await f.Asignaciones.AsignarAsync(new NuevaAsignacion(
            TipoAsignacion.Prestamo, f.Ana.Id, null, [ItemEntrega.DeActivo(laptop.Id)], f.Hoy, f.Hoy.AddDays(2)));

        Assert.Empty(await f.Consultas.PrestamosVencidosAsync());
        f.Reloj.Ahora = f.Reloj.Ahora.AddDays(5);
        Assert.Single(await f.Consultas.PrestamosVencidosAsync());

        await f.Asignaciones.DevolverAsync(new NuevaDevolucion([new ItemDevolucion(entrega.AsignacionesEntregadas[0].Id)], f.Hoy));
        Assert.Empty(await f.Consultas.PrestamosVencidosAsync());
        Assert.Contains(await f.Consultas.BitacoraActivoAsync(laptop.Id), e => e.Detalle.Contains("3 día(s) de retraso"));
    }

    [Fact]
    public async Task Extender_un_prestamo_cambia_la_fecha_compromiso()
    {
        using var f = new Fixture();
        var laptop = await f.LaptopAsync("MD00010", UsoActivo.Prestamo);
        var entrega = await f.Asignaciones.AsignarAsync(new NuevaAsignacion(
            TipoAsignacion.Prestamo, f.Ana.Id, null, [ItemEntrega.DeActivo(laptop.Id)], f.Hoy, f.Hoy.AddDays(2)));

        await f.Asignaciones.ExtenderPrestamoAsync(entrega.AsignacionesEntregadas[0].Id, f.Hoy.AddDays(10));

        var a = await f.Db.Asignaciones.AsNoTracking().SingleAsync();
        Assert.Equal(f.Hoy.AddDays(10), a.FechaCompromiso);
    }
}
