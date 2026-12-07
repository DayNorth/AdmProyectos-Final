using PetaloVerde.Nucleo.Aplicacion.Puertos;
using PetaloVerde.Nucleo.Aplicacion.Resultados;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Nucleo.Aplicacion;

public sealed class ServicioReportes(IConsultasPiloto consultas, TimeProvider reloj)
{
    public async Task<ResultadoPanel> Panel(DateOnly? desde, DateOnly? hasta, CancellationToken cancelacion)
    {
        var reporte = await Reporte(desde, hasta, cancelacion);
        var inventario = await consultas.Inventario(cancelacion);
        var pedidos = reporte.Pedidos;
        return new ResultadoPanel(reporte.Periodo.Desde, reporte.Periodo.Hasta, pedidos.Count, inventario.Count(elemento => elemento.Disponible > 0),
            inventario.Where(elemento => elemento.Disponible < elemento.Producto.StockMinimo).ToArray(), reporte.Resumen,
            pedidos.GroupBy(pedido => pedido.Estado).Select(grupo => new ConteoEstado(grupo.Key, grupo.Count())).ToArray(),
            pedidos.Take(5).ToArray());
    }

    public async Task<ResultadoReporte> Reporte(DateOnly? desde, DateOnly? hasta, CancellationToken cancelacion)
    {
        var periodo = ResolverPeriodo(desde, hasta);
        var pedidos = await consultas.Pedidos(periodo.Desde, periodo.Hasta, null, cancelacion);
        return new ResultadoReporte(periodo, Analisis.ResumirVentas(pedidos, periodo.Desde, periodo.Hasta), pedidos);
    }

    public async Task<ResultadoPronostico> ConsultarPronostico(int horizonte, CancellationToken cancelacion, DateOnly? inicio = null)
    {
        if (horizonte is not (7 or 14 or 28))
            throw new ExcepcionNegocio("Elegí un horizonte de 7, 14 o 28 días.");
        var hoy = Reglas.Hoy(reloj);
        var corte = Reglas.Lunes(hoy);
        var fechaInicio = inicio ?? hoy;
        if (fechaInicio < hoy || fechaInicio > hoy.AddDays(366))
            throw new ExcepcionNegocio("Elegí una fecha de inicio entre hoy y los próximos 366 días.");
        var inicioHistorial = CalendarioDemanda.InicioHistorico(corte);
        var inventario = await consultas.Inventario(cancelacion);
        var cobertura = await consultas.Cobertura(inicioHistorial, cancelacion);
        var ventas = await consultas.VentasPorProducto(inicioHistorial, corte.AddDays(-1), cancelacion);
        var elementos = Analisis.EstimarDemanda(hoy, horizonte, inventario, cobertura, ventas, fechaInicio);
        return new ResultadoPronostico(hoy, corte, horizonte, elementos, fechaInicio);
    }

    public Task RegistrarSemana(DateOnly semana, string? eventoComercial, CancellationToken cancelacion)
    {
        if (semana.Year < 2000 || semana.DayOfWeek != DayOfWeek.Monday || semana >= Reglas.Lunes(Reglas.Hoy(reloj)))
            throw new ExcepcionNegocio("Seleccioná el lunes de una semana completa anterior.");
        var etiqueta = Reglas.Opcional(eventoComercial, 100, "Evento");
        return consultas.RegistrarSemana(new SemanaObservada { Semana = semana, Origen = "Registro operativo verificado", Evento = etiqueta }, cancelacion);
    }

    public async Task GenerarPronosticosSemanales(CancellationToken cancelacion)
    {
        var resultado = await ConsultarPronostico(28, cancelacion);
        await consultas.GuardarPronosticos(resultado.Elementos.SelectMany(elemento => elemento.Proyecciones).ToArray(), cancelacion);
    }

    private PeriodoReporte ResolverPeriodo(DateOnly? desde, DateOnly? hasta)
    {
        var fin = hasta ?? Reglas.Hoy(reloj);
        var inicio = desde ?? new DateOnly(fin.Year, fin.Month, 1);
        if (inicio.Year < 2000 || fin < inicio || fin.DayNumber - inicio.DayNumber > 366)
            throw new ExcepcionNegocio("Elegí un período válido de hasta 367 días desde el año 2000.");
        return new PeriodoReporte(inicio, fin);
    }
}
