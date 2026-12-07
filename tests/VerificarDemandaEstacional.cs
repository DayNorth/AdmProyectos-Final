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
