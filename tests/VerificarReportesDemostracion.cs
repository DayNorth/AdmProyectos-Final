using PetaloVerde.Api.Persistencia;
using PetaloVerde.Nucleo.Aplicacion;
using PetaloVerde.Nucleo.Dominio;

internal static class VerificarReportesDemostracion
{
    internal static void Ejecutar()
    {
        var ordinaria = CostosDemostracion.Calcular("Peonías", "Flores de corte", new DateOnly(2026, 10, 5));
        var navidad = CostosDemostracion.Calcular("Peonías", "Flores de corte", new DateOnly(2026, 12, 25));
        if (ordinaria != 1120m || navidad != 1254.4m)
            throw new InvalidOperationException("El costo simulado debe reflejar la temporada del pedido.");
        var hoy = new DateOnly(2026, 12, 6);
        var inicio = hoy.AddDays(-120);
        var dias = Enumerable.Range(0, 120).Select(inicio.AddDays).ToArray();
        var cliente = new Cliente { Id = 1, Nombre = "Ana", Correo = "ana@example.test", Telefono = "", Direccion = "" };
        var catalogo = ReportesDemostracion.CrearCatalogo(inicio);
        var pedidos = ReportesDemostracion.CrearPedidos(dias, [cliente], catalogo).ToArray();
        var desde = new DateOnly(2026, 12, 1);
        var resumen = Analisis.ResumirVentas(pedidos.Where(pedido => pedido.FechaPedido >= desde).ToArray(), desde, hoy);
        var trimestre = Analisis.ResumirVentas(pedidos, inicio, hoy);

        if (pedidos.Any(pedido => pedido.FechaPedido < inicio || pedido.FechaPedido >= hoy || pedido.Estado != EstadoPedido.Entregado)
            || pedidos.Select(pedido => pedido.Canal).Distinct().Count() != 4
            || pedidos.Select(pedido => pedido.Total).Distinct().Count() < 10)
            throw new InvalidOperationException("El histórico de prueba debe incluir fechas válidas, cuatro canales y tickets variados.");

        if (resumen.Pedidos == 0 || trimestre.PorCategoria.Count != 4
            || trimestre.PorCategoria.Sum(categoria => categoria.Ventas) != trimestre.Ventas
            || trimestre.PorSemana.Sum(semana => semana.Ventas) != trimestre.Ventas
            || trimestre.PorProducto.Sum(producto => producto.Ventas) != trimestre.Ventas
            || trimestre.TicketPromedio != trimestre.Ventas / trimestre.Pedidos)
            throw new InvalidOperationException("Las ventas, los pedidos, las categorías y el ticket promedio deben conciliar.");

        var primeraClave = ReportesDemostracion.CrearPedidos(dias.Skip(1).ToArray(), [cliente], catalogo).First().ClaveConfirmacion;
        if (primeraClave != pedidos[0].ClaveConfirmacion)
            throw new InvalidOperationException("El identificador que evita duplicar el lote debe ser estable.");
    }
}
