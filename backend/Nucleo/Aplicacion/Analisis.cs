using PetaloVerde.Nucleo.Aplicacion.Resultados;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Nucleo.Aplicacion;

public static class Analisis
{
    private const int SEMANAS_ENTRENAMIENTO = 4;
    public const int SEMANAS_HISTORIAL = 9;
    private const int TEMPORADAS_COMPARABLES = 2;
    private const string METODO_RECIENTE = "Promedio de semanas recientes sin festivos";

    public static ResumenVentas ResumirVentas(IReadOnlyList<Pedido> pedidos, DateOnly desde, DateOnly hasta)
    {
        var reconocidos = pedidos.Where(pedido => pedido.Estado == EstadoPedido.Entregado).ToArray();
        var ventas = reconocidos.Sum(pedido => pedido.Total);
        var totalesSemanales = reconocidos.GroupBy(pedido => Reglas.Lunes(pedido.FechaPedido))
            .ToDictionary(grupo => grupo.Key, grupo => grupo.Sum(pedido => pedido.Total));
        var primeraSemana = Reglas.Lunes(desde);
        var semanas = Enumerable.Range(0, (hasta.DayNumber - primeraSemana.DayNumber) / 7 + 1)
            .Select(indice => primeraSemana.AddDays(indice * 7))
            .Select(semana => new VentasSemanales(semana, totalesSemanales.GetValueOrDefault(semana))).ToArray();
        var lineasVendidas = reconocidos.SelectMany(pedido => pedido.Lineas).ToArray();
        var categorias = lineasVendidas.GroupBy(linea => linea.Producto.Categoria)
            .Select(grupo => new VentasCategoria(grupo.Key, grupo.Sum(linea => linea.PrecioUnitario * linea.Cantidad)))
            .OrderByDescending(categoria => categoria.Ventas).ToArray();
        var productos = lineasVendidas.GroupBy(linea => new { linea.ProductoId, linea.Producto.Nombre })
            .Select(grupo => new VentasProducto(grupo.Key.ProductoId, grupo.Key.Nombre,
                grupo.Sum(linea => (long)linea.Cantidad), grupo.Sum(linea => linea.PrecioUnitario * linea.Cantidad)))
            .OrderByDescending(producto => producto.Ventas).ThenBy(producto => producto.Producto).ToArray();
        var lineasSinCosto = lineasVendidas.Count(linea => linea.CostoUnitario is null);
        decimal? costoVentas = lineasVendidas.Length > 0 && lineasSinCosto == 0
            ? lineasVendidas.Sum(linea => linea.CostoUnitario!.Value * linea.Cantidad)
            : null;
        var margenBruto = ventas - costoVentas;
        return new ResumenVentas(ventas, reconocidos.Length, reconocidos.Length == 0 ? null : ventas / reconocidos.Length,
            semanas, categorias, productos, costoVentas, margenBruto, ventas > 0 ? margenBruto / ventas * 100m : null,
            lineasSinCosto, lineasVendidas.Any(linea => linea.CostoSimulado));
    }

    public static IReadOnlyList<PronosticoProducto> EstimarDemanda(DateOnly hoy, int horizonte, IReadOnlyList<ExistenciaProducto> inventario,
        IReadOnlyList<SemanaObservada> cobertura, IReadOnlyList<VentaProductoDia> ventasDiarias, DateOnly? inicio = null)
    {
        var corte = Reglas.Lunes(hoy);
        var semanasCompletas = Enumerable.Range(0, SEMANAS_HISTORIAL)
            .Select(indice => corte.AddDays((indice - SEMANAS_HISTORIAL) * 7)).ToArray();
        var observadas = cobertura.Where(semana => semana.Semana < corte).ToDictionary(semana => semana.Semana);
        var semanasFestivas = observadas.Keys.Select(semana => (Semana: semana, Temporada: CalendarioDemanda.Temporada(semana)))
            .Where(registro => registro.Temporada is not null)
            .ToLookup(registro => registro.Temporada, registro => registro.Semana);
        var fechaInicio = inicio ?? hoy;
        var fin = fechaInicio.AddDays(horizonte);
        var ventas = ventasDiarias.Where(venta => venta.Fecha < corte)
            .GroupBy(venta => (Semana: Reglas.Lunes(venta.Fecha), venta.ProductoId))
            .ToDictionary(grupo => grupo.Key, grupo => grupo.Sum(venta => venta.Cantidad));

        return inventario.Select(elemento =>
        {
            var productoId = elemento.Producto.Id;
            PuntoDemanda LeerSemana(DateOnly semana) =>
                semana >= elemento.Producto.DisponibleDesde && observadas.TryGetValue(semana, out var observacion)
                    ? new PuntoDemanda(semana, ventas.GetValueOrDefault((semana, productoId)), observacion.Origen,
                        observacion.Evento ?? CalendarioDemanda.Temporada(semana))
                    : new PuntoDemanda(semana, null, null, null);

            var semanasOrdinarias = semanasCompletas.Where(semana => CalendarioDemanda.Temporada(semana) is null)
                .Select(LeerSemana).ToArray();
            var promedio = Promedio(semanasOrdinarias.TakeLast(SEMANAS_ENTRENAMIENTO));
            var semanasMostradas = semanasCompletas.ToHashSet();
            var proyecciones = new List<Pronostico>();
            decimal? estimacion = 0;

            for (var semana = Reglas.Lunes(fechaInicio); semana < fin; semana = semana.AddDays(7))
            {
                var temporada = CalendarioDemanda.Temporada(semana);
                var comparables = temporada is null ? [] : semanasFestivas[temporada]
                    .Where(anterior => anterior.Year < semana.Year && anterior >= elemento.Producto.DisponibleDesde)
                    .OrderDescending().Take(TEMPORADAS_COMPARABLES).Select(LeerSemana).ToArray();
                semanasMostradas.UnionWith(comparables.Select(punto => punto.Semana));

                decimal? demandaEstacional = comparables.Length == TEMPORADAS_COMPARABLES ? Promedio(comparables) : null;
                var cantidadSemanal = demandaEstacional ?? promedio;
                if (cantidadSemanal is not decimal cantidad)
                {
                    estimacion = null;
                    continue;
                }

                var metodo = demandaEstacional.HasValue
                    ? $"{temporada} · {TEMPORADAS_COMPARABLES} temporadas comparables"
                    : temporada is null ? METODO_RECIENTE : $"{temporada} · historial estacional insuficiente, promedio reciente";
                var diaInicio = Math.Max(semana.DayNumber, fechaInicio.DayNumber);
                var diaFin = Math.Min(semana.AddDays(7).DayNumber, fin.DayNumber);
                estimacion += cantidad * (diaFin - diaInicio) / 7;
                proyecciones.Add(new Pronostico { ProductoId = productoId, Semana = semana, Corte = corte, Cantidad = cantidad, Metodo = metodo });
            }

            var historial = semanasMostradas.Order().Select(LeerSemana).ToArray();
            estimacion = estimacion.HasValue ? decimal.Round(estimacion.Value, 8) : null;
            var evaluacion = new List<(decimal ErrorPromedio, decimal ErrorUltimaSemana)>();
            for (var indice = SEMANAS_ENTRENAMIENTO; indice < semanasOrdinarias.Length; indice++)
            {
                var esperado = Promedio(semanasOrdinarias[(indice - SEMANAS_ENTRENAMIENTO)..indice]);
                if (esperado is decimal predicho && semanasOrdinarias[indice].Cantidad is long real)
                    evaluacion.Add((Math.Abs(predicho - real), Math.Abs((decimal)semanasOrdinarias[indice - 1].Cantidad!.Value - real)));
            }

            var reposicion = estimacion is decimal demanda ? Math.Max(0, (long)Math.Ceiling(demanda) - elemento.Disponible) : (long?)null;
            return new PronosticoProducto(productoId, elemento.Producto.Nombre, elemento.Disponible, estimacion, reposicion, historial, proyecciones,
                evaluacion.Count, evaluacion.Count == 0 ? null : evaluacion.Average(punto => punto.ErrorPromedio),
                evaluacion.Count == 0 ? null : evaluacion.Average(punto => punto.ErrorUltimaSemana),
                estimacion * elemento.Producto.Precio);
        }).OrderByDescending(elemento => elemento.Estimacion).ThenBy(elemento => elemento.Producto).ToArray();
    }

    private static decimal? Promedio(IEnumerable<PuntoDemanda> semanas)
    {
        var cantidades = semanas.Select(semana => semana.Cantidad).ToArray();
        return cantidades.Length > 0 && cantidades.All(cantidad => cantidad.HasValue) ? cantidades.Average(cantidad => (decimal)cantidad!.Value) : null;
    }
}
