using PetaloVerde.Nucleo.Aplicacion.Resultados;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Nucleo.Aplicacion;

public static class Analisis
{
    // Nivel reciente: últimas 8 semanas ordinarias dentro de 12 semanas, con más peso a las recientes.
    private const int SEMANAS_NIVEL = 8;
    private const int MINIMO_SEMANAS_NIVEL = 4;
    private const int VENTANA_NIVEL_SEMANAS = 12;
    // Índice estacional por mes: años anteriores con al menos 40 semanas ordinarias alrededor del mes.
    private const int ANIOS_INDICE = 3;
    private const int MINIMO_ANIOS_INDICE = 2;
    private const int MINIMO_SEMANAS_ANUALES = 40;
    private const decimal INDICE_MINIMO = 0.5m;
    private const decimal INDICE_MAXIMO = 2m;
    public const int SEMANAS_HISTORIAL = 9;
    private const int TEMPORADAS_COMPARABLES = 2;
    private const string METODO_RECIENTE = "Promedio de semanas recientes sin festivos";
    private static readonly string[] MESES = ["enero", "febrero", "marzo", "abril", "mayo", "junio", "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre"];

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
            // Semanas ordinarias observadas de todo el histórico, de la más antigua a la más reciente.
            var observadasOrdinarias = Enumerable.Range(0, (corte.DayNumber - CalendarioDemanda.InicioHistorico(corte).DayNumber) / 7)
                .Select(indice => CalendarioDemanda.InicioHistorico(corte).AddDays(indice * 7))
                .Where(semana => CalendarioDemanda.Temporada(semana) is null)
                .Select(LeerSemana).Where(punto => punto.Cantidad.HasValue)
                .Select(punto => (punto.Semana, Cantidad: (decimal)punto.Cantidad!.Value)).ToArray();
            var ultimaOrdinaria = semanasCompletas.Last(semana => CalendarioDemanda.Temporada(semana) is null);
            var tieneUltimaSemana = observadasOrdinarias.Any(punto => punto.Semana == ultimaOrdinaria);
            var indices = new Dictionary<(int, int), (decimal? Valor, int Anios)>();
            (decimal? Valor, int Anios) Indice(DateOnly semana)
            {
                var referencia = semana.AddDays(3);
                var clave = (referencia.Year, referencia.Month);
                if (!indices.TryGetValue(clave, out var indice))
                    indices[clave] = indice = IndiceEstacional(observadasOrdinarias, referencia);
                return indice;
            }
            decimal? Nivel(DateOnly antesDe)
            {
                var recientes = observadasOrdinarias.Where(punto => punto.Semana < antesDe && punto.Semana >= antesDe.AddDays(-7 * VENTANA_NIVEL_SEMANAS))
                    .TakeLast(SEMANAS_NIVEL).ToArray();
                if (recientes.Length < MINIMO_SEMANAS_NIVEL)
                    return null;
                // Cada semana se desestacionaliza con el índice de su mes antes de promediar.
                var pesos = Enumerable.Range(1, recientes.Length).Select(peso => (decimal)peso).ToArray();
                var suma = recientes.Select((punto, posicion) => pesos[posicion] * punto.Cantidad / (Indice(punto.Semana).Valor ?? 1m)).Sum();
                return suma / pesos.Sum();
            }
            var promedio = tieneUltimaSemana ? Nivel(corte) : null;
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
                var indiceMes = temporada is null ? Indice(semana) : (null, 0);
                var cantidadSemanal = demandaEstacional ?? (promedio is decimal nivel ? nivel * (indiceMes.Valor ?? 1m) : null);
                if (cantidadSemanal is not decimal cantidad)
                {
                    estimacion = null;
                    continue;
                }

                var metodo = demandaEstacional.HasValue
                    ? $"{temporada} · {TEMPORADAS_COMPARABLES} temporadas comparables"
                    : temporada is not null ? $"{temporada} · historial estacional insuficiente, promedio reciente"
                    : indiceMes.Valor.HasValue
                        ? $"Nivel reciente × índice de {MESES[semana.AddDays(3).Month - 1]} ({FormatearIndice(indiceMes.Valor.Value)}, {indiceMes.Anios} años)"
                        : METODO_RECIENTE;
                var diaInicio = Math.Max(semana.DayNumber, fechaInicio.DayNumber);
                var diaFin = Math.Min(semana.AddDays(7).DayNumber, fin.DayNumber);
                estimacion += cantidad * (diaFin - diaInicio) / 7;
                proyecciones.Add(new Pronostico { ProductoId = productoId, Semana = semana, Corte = corte, Cantidad = cantidad, Metodo = metodo });
            }

            var historial = semanasMostradas.Order().Select(LeerSemana).ToArray();
            estimacion = estimacion.HasValue ? decimal.Round(estimacion.Value, 8) : null;
            var evaluacion = new List<(decimal ErrorPromedio, decimal ErrorUltimaSemana)>();
            // Se evalúa el mismo método con la información anterior a cada semana, frente a repetir la semana previa.
            foreach (var objetivo in semanasOrdinarias.Where(punto => punto.Cantidad.HasValue))
            {
                var anterior = observadasOrdinarias.LastOrDefault(punto => punto.Semana < objetivo.Semana);
                if (Nivel(objetivo.Semana) is decimal nivelPrevio && anterior.Semana != default)
                {
                    var predicho = nivelPrevio * (Indice(objetivo.Semana).Valor ?? 1m);
                    var real = (decimal)objetivo.Cantidad!.Value;
                    evaluacion.Add((Math.Abs(predicho - real), Math.Abs(anterior.Cantidad - real)));
                }
            }

            var reposicion = estimacion is decimal demanda ? Math.Max(0, (long)Math.Ceiling(demanda) - elemento.Disponible) : (long?)null;
            return new PronosticoProducto(productoId, elemento.Producto.Nombre, elemento.Disponible, estimacion, reposicion, historial, proyecciones,
                evaluacion.Count, evaluacion.Count == 0 ? null : evaluacion.Average(punto => punto.ErrorPromedio),
                evaluacion.Count == 0 ? null : evaluacion.Average(punto => punto.ErrorUltimaSemana),
                estimacion * elemento.Producto.Precio);
        }).OrderByDescending(elemento => elemento.Estimacion).ThenBy(elemento => elemento.Producto).ToArray();
    }

    private static string FormatearIndice(decimal indice) => indice.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);

    // Ventas del mes entre el promedio del año centrado en ese mes, promediado entre años anteriores.
    private static (decimal? Valor, int Anios) IndiceEstacional(IReadOnlyList<(DateOnly Semana, decimal Cantidad)> observadas, DateOnly referencia)
    {
        var razones = new List<decimal>();
        for (var anio = referencia.Year - 1; anio >= referencia.Year - ANIOS_INDICE; anio--)
        {
            var centro = new DateOnly(anio, referencia.Month, 15);
            var ventana = observadas.Where(punto => Math.Abs(punto.Semana.AddDays(3).DayNumber - centro.DayNumber) <= 182).ToArray();
            var delMes = ventana.Where(punto => punto.Semana.AddDays(3).Year == anio && punto.Semana.AddDays(3).Month == referencia.Month).ToArray();
            if (ventana.Length < MINIMO_SEMANAS_ANUALES || delMes.Length < 2)
                continue;
            var lineaBase = ventana.Average(punto => punto.Cantidad);
            if (lineaBase > 0)
                razones.Add(delMes.Average(punto => punto.Cantidad) / lineaBase);
        }
        return razones.Count < MINIMO_ANIOS_INDICE ? (null, razones.Count)
            : (Math.Clamp(razones.Average(), INDICE_MINIMO, INDICE_MAXIMO), razones.Count);
    }

    private static decimal? Promedio(IEnumerable<PuntoDemanda> semanas)
    {
        var cantidades = semanas.Select(semana => semana.Cantidad).ToArray();
        return cantidades.Length > 0 && cantidades.All(cantidad => cantidad.HasValue) ? cantidades.Average(cantidad => (decimal)cantidad!.Value) : null;
    }
}
