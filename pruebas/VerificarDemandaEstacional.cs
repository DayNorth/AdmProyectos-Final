using PetaloVerde.Api.Persistencia;
using PetaloVerde.Nucleo.Aplicacion;
using PetaloVerde.Nucleo.Aplicacion.Resultados;
using PetaloVerde.Nucleo.Dominio;

internal static class VerificarDemandaEstacional
{
    internal static void Ejecutar()
    {
        var hoy = new DateOnly(2026, 12, 7);
        var finDeAno = new DateOnly(2026, 12, 28);
        var navidad = new DateOnly(2026, 12, 21);
        var rosa = new Producto { Id = 1, Nombre = "Rosas blancas", Categoria = "Flores", Descripcion = "", Precio = 1500 };
        ExistenciaProducto[] inventario = [new(rosa, 18, [])];

        var ventas = Enumerable.Range(1, 4).Select(indice => new VentaProductoDia(hoy.AddDays(-7 * indice), rosa.Id, 12))
            .Concat([
                new VentaProductoDia(new DateOnly(2024, 12, 30), rosa.Id, 32),
                new VentaProductoDia(new DateOnly(2025, 12, 29), rosa.Id, 44),
                new VentaProductoDia(new DateOnly(2025, 12, 22), rosa.Id, 58),
                new VentaProductoDia(new DateOnly(2024, 12, 23), rosa.Id, 42),
                new VentaProductoDia(finDeAno, rosa.Id, 1000)
            ]).ToArray();
        var cobertura = ventas.Select(venta => new SemanaObservada { Semana = venta.Fecha, Origen = "Prueba" }).ToArray();

        var cierre = Analisis.EstimarDemanda(hoy, 7, inventario, cobertura, ventas, finDeAno).Single();
        Comprobar(cierre.Estimacion == 38 && cierre.Reposicion == 20 && cierre.ValorEstimado == 57000, "Promedio de dos cierres anteriores sin incluir ventas futuras");
        Comprobar(cierre.Proyecciones.Single().Metodo?.StartsWith(CalendarioDemanda.FIN_DE_ANO, StringComparison.Ordinal) == true
            && cierre.Historial.Any(punto => punto.Semana == new DateOnly(2024, 12, 30)), "Origen visible del pronóstico estacional");
        Comprobar(Analisis.EstimarDemanda(hoy, 7, inventario, cobertura, ventas, navidad).Single().Estimacion == 50,
            "Navidad usa sus propias semanas comparables");
        Comprobar(Analisis.EstimarDemanda(hoy, 14, inventario, cobertura, ventas, finDeAno).Single().Estimacion == 50,
            "Un horizonte mixto combina temporada y promedio reciente");
        var incompleta = cobertura.Where(semana => semana.Semana != new DateOnly(2024, 12, 30)).ToArray();
        Comprobar(Analisis.EstimarDemanda(hoy, 7, inventario, incompleta, ventas, finDeAno).Single().Estimacion == 12,
            "Una sola temporada comparable conserva el promedio reciente");

        Comprobar(CalendarioDemanda.Temporada(new DateOnly(2026, 2, 9)) == CalendarioDemanda.SAN_VALENTIN
            && CalendarioDemanda.Temporada(new DateOnly(2026, 3, 16)) == CalendarioDemanda.DIA_DEL_PADRE
            && CalendarioDemanda.Temporada(new DateOnly(2026, 8, 10)) == CalendarioDemanda.DIA_DE_LA_MADRE
            && CalendarioDemanda.Temporada(new DateOnly(2026, 4, 6)) is null,
            "Los festivos fijos caen en la semana que contiene su fecha");

        // Tres años con crecimiento anual de 10 % y mayo 60 % más alto: el nivel reciente y el índice del mes se combinan.
        var inicioSerie = CalendarioDemanda.InicioHistorico(new DateOnly(2026, 4, 27));
        var semanasSerie = Enumerable.Range(0, 157).Select(indice => inicioSerie.AddDays(indice * 7))
            .Where(semana => semana < new DateOnly(2026, 4, 27)).ToArray();
        long Semanal(DateOnly semana) => (long)Math.Round(100 * Math.Pow(1.1, semana.Year - 2023) * (semana.AddDays(3).Month == 5 ? 1.6 : 1));
        var ventasSerie = semanasSerie.Select(semana => new VentaProductoDia(semana, rosa.Id, Semanal(semana))).ToArray();
        var coberturaSerie = semanasSerie.Select(semana => new SemanaObservada { Semana = semana, Origen = "Prueba" }).ToArray();
        var mayo = Analisis.EstimarDemanda(new DateOnly(2026, 4, 27), 7, inventario, coberturaSerie, ventasSerie, new DateOnly(2026, 5, 4)).Single();
        var esperadoMayo = 100 * 1.1 * 1.1 * 1.1 * 1.6;
        var promedioReciente = ventasSerie.TakeLast(4).Average(venta => venta.Cantidad);
        Comprobar(mayo.Estimacion is decimal estimadoMayo && Math.Abs((double)estimadoMayo - esperadoMayo) / esperadoMayo < 0.1
            && Math.Abs(promedioReciente - esperadoMayo) / esperadoMayo > 0.25
            && mayo.Proyecciones.Single().Metodo?.Contains("índice de mayo", StringComparison.Ordinal) == true,
            "El índice del mes y el nivel reciente anticipan la temporada alta que el promedio de 4 semanas no ve");
        var sinHistoria = Analisis.EstimarDemanda(new DateOnly(2026, 4, 27), 7, inventario, coberturaSerie.TakeLast(20).ToArray(), ventasSerie, new DateOnly(2026, 5, 4)).Single();
        Comprobar(sinHistoria.Proyecciones.Single().Metodo == "Promedio de semanas recientes sin festivos",
            "Con menos de dos años de historial vuelve al promedio reciente");

        // Sobre el histórico simulado, el método nuevo falla menos que el promedio de 4 semanas y que repetir la semana previa.
        {
            var cli = new Cliente { Id = 1, Nombre = "P", Correo = "p@e.t", Telefono = "1", Direccion = "" };
            var h = new DateOnly(2026, 12, 7);
            var ini = CalendarioDemanda.InicioHistorico(h);
            var pedidos = new List<Pedido>();
            for (var w = ini; w < h; w = w.AddDays(7)) pedidos.AddRange(HistoricoDemostracion.CrearPedidos(w, [cli], [rosa]));
            var vs = pedidos.GroupBy(pe => Reglas.Lunes(pe.FechaPedido)).Select(g => new VentaProductoDia(g.Key, rosa.Id, g.Sum(pe => pe.Lineas.Sum(l => (long)l.Cantidad)))).ToArray();
            var cb = vs.Select(v => new SemanaObservada { Semana = v.Fecha, Origen = "x" }).ToArray();
            double eN = 0, e4 = 0, eU = 0; var nn = 0;
            for (var objetivo = new DateOnly(2025, 12, 8); objetivo < h; objetivo = objetivo.AddDays(7))
            {
                if (CalendarioDemanda.Temporada(objetivo) is not null) continue;
                var vsCorte = vs.Where(v => v.Fecha < objetivo).ToArray(); var cbCorte = cb.Where(c => c.Semana < objetivo).ToArray();
                var r = Analisis.EstimarDemanda(objetivo, 7, inventario, cbCorte, vsCorte, objetivo).Single();
                var real = vs.FirstOrDefault(v => v.Fecha == objetivo)?.Cantidad;
                if (r.Estimacion is not decimal est || real is not long rr) continue;
                eN += Math.Abs((double)est - rr); e4 += Math.Abs(vsCorte.TakeLast(4).Average(v => v.Cantidad) - rr); eU += Math.Abs(vsCorte.Last().Cantidad - rr); nn++;
            }
            Comprobar(nn >= 40 && eN < e4 && eN < eU, "El método nuevo mejora el error del promedio de 4 semanas en el histórico simulado");
        }
        var cliente = new Cliente { Id = 1, Nombre = "Prueba", Correo = "prueba@example.test", Telefono = "1", Direccion = "" };
        var pedidosNormales = HistoricoDemostracion.CrearPedidos(hoy, [cliente], [rosa]).ToArray();
        var pedidosFestivos = HistoricoDemostracion.CrearPedidos(finDeAno, [cliente], [rosa]).ToArray();
        Comprobar(pedidosFestivos.Length > pedidosNormales.Length
            && pedidosFestivos.Sum(pedido => pedido.Lineas.Sum(linea => linea.Cantidad)) > pedidosNormales.Sum(pedido => pedido.Lineas.Sum(linea => linea.Cantidad)),
            "El histórico simulado refleja mayor demanda de rosas a fin de año");
        Comprobar(pedidosFestivos.All(pedido => pedido.FechaPedido >= finDeAno && pedido.FechaPedido < finDeAno.AddDays(7)
            && pedido.Total == pedido.Lineas.Sum(linea => linea.Cantidad * linea.PrecioUnitario)),
            "Los pedidos simulados tienen fechas y totales coherentes");
    }

    private static void Comprobar(bool condicion, string descripcion)
    {
        if (!condicion)
            throw new InvalidOperationException(descripcion);
    }
}
