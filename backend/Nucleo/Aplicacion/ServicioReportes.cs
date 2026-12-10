using PetaloVerde.Nucleo.Aplicacion.Puertos;
using PetaloVerde.Nucleo.Aplicacion.Resultados;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Nucleo.Aplicacion;

public sealed class ServicioReportes(IConsultasPiloto consultas, TimeProvider reloj, DepositoReparto? deposito = null)
{
    // Rendimiento supuesto para traducir kilómetros a combustible; reemplazar con el consumo medido de cada vehículo.
    private static double KilometrosPorLitro(string vehiculo) => vehiculo == "Motocicleta" ? 40 : 12;

    public async Task<ResumenOperacion> Operacion(DateOnly? desde, DateOnly? hasta, CancellationToken cancelacion)
    {
        var periodo = ResolverPeriodo(desde, hasta);
        var pedidos = await consultas.EntregasProgramadas(periodo.Desde, periodo.Hasta, cancelacion);
        var entregadas = pedidos.Where(pedido => pedido.Entrega!.Estado == EstadoPedido.Entregado).ToArray();

        // Express no promete una franja, así que no entra en la puntualidad.
        var puntualidad = entregadas.Select(pedido => pedido.Entrega!)
            .Where(entrega => entrega.Franja != FranjaReparto.EXPRESS && entrega.FechaEntrega is not null)
            .Select(entrega => (entrega, limite: entrega.VentanaFin
                ?? FranjaReparto.REGULARES.FirstOrDefault(franja => franja.Codigo == entrega.FranjaOperativa)?.Fin))
            .Where(par => par.limite is not null)
            .Select(par => par.entrega.FechaEntrega!.Value.ToOffset(TimeSpan.FromHours(-6)).DateTime
                <= par.entrega.FechaProgramada.ToDateTime(par.limite!.Value))
            .ToArray();

        var minutos = 0;
        var kilometros = 0d;
        var litros = 0d;
        var comparadas = 0;
        if (deposito is { Latitud: not null, Longitud: not null })
        {
            // shortcut: se recalculan las rutas en cada consulta; con muchos meses de historial conviene guardar el ahorro por jornada.
            var jornadas = pedidos.Where(pedido => pedido.Estado != EstadoPedido.Cancelado
                    && pedido.Entrega is { Latitud: not null, Longitud: not null, VentanaInicio: not null, VentanaFin: not null }
                    && pedido.Entrega.Franja != FranjaReparto.EXPRESS && pedido.Entrega.FranjaOperativa is not null)
                .GroupBy(pedido => (pedido.Entrega!.FechaProgramada, pedido.Entrega.FranjaOperativa));
            foreach (var jornada in jornadas)
            {
                var franja = FranjaReparto.Buscar(jornada.Key.FranjaOperativa);
                var plan = PlanificadorRutas.Calcular(jornada.Key.FechaProgramada, deposito, franja.Inicio, franja.Fin,
                    FranjaReparto.VEHICULOS, jornada.ToArray());
                // Solo es comparable si ambos recorridos atienden las mismas entregas.
                var normales = plan.RutasNormales.SelectMany(ruta => ruta.Paradas).Select(parada => parada.PedidoId).ToHashSet();
                if (normales.Count == 0 || !normales.SetEquals(plan.Rutas.SelectMany(ruta => ruta.Paradas).Select(parada => parada.PedidoId)))
                    continue;
                comparadas++;
                minutos += plan.RutasNormales.Sum(ruta => ruta.MinutosViaje) - plan.Rutas.Sum(ruta => ruta.MinutosViaje);
                kilometros += plan.RutasNormales.Sum(ruta => ruta.Kilometros) - plan.Rutas.Sum(ruta => ruta.Kilometros);
                litros += plan.RutasNormales.Sum(ruta => ruta.Kilometros / KilometrosPorLitro(ruta.Vehiculo))
                    - plan.Rutas.Sum(ruta => ruta.Kilometros / KilometrosPorLitro(ruta.Vehiculo));
            }
        }

        var dias = periodo.Hasta.DayNumber - periodo.Desde.DayNumber + 1;
        var anterior = periodo.Desde.AddDays(-dias);
        var descartes = await consultas.Descartes(anterior, periodo.Hasta, cancelacion);
        var recepciones = await consultas.Recepciones(anterior, periodo.Hasta, cancelacion);
        int Actual(IReadOnlyList<MovimientoFlor> movimientos) => movimientos.Where(m => m.Fecha >= periodo.Desde).Sum(m => m.Cantidad);
        int Previo(IReadOnlyList<MovimientoFlor> movimientos) => movimientos.Where(m => m.Fecha < periodo.Desde).Sum(m => m.Cantidad);
        return new ResumenOperacion(entregadas.Length, puntualidad.Length, puntualidad.Count(aTiempo => aTiempo),
            comparadas, minutos, kilometros, litros,
            Actual(descartes), Actual(recepciones), Previo(descartes), Previo(recepciones));
    }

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
