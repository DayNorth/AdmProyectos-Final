using PetaloVerde.Api.Persistencia;
using PetaloVerde.Nucleo.Dominio;

internal static class VerificarEntregasDemostracion
{
    internal static void Ejecutar()
    {
        var hoy = new DateOnly(2026, 12, 6);
        var producto = new Producto { Id = 3, Nombre = "Eucalipto", Categoria = "Follaje", Descripcion = "", Precio = 850 };
        var cliente = new Cliente { Id = 1, Nombre = "Ana", Correo = "ana@example.test", Telefono = "8888-0102", Direccion = "San Pedro" };
        var pedidos = EntregasDemostracion.CrearPedidos(hoy, producto, 12, [cliente]);
        var estados = pedidos.Select(pedido => pedido.Estado).ToArray();

        if (!estados.SequenceEqual([EstadoPedido.Pendiente, EstadoPedido.EnPreparacion, EstadoPedido.EnCamino, EstadoPedido.Entregado]))
            throw new InvalidOperationException("Faltan estados del recorrido de entregas.");

        var preparado = pedidos.Single(pedido => pedido.Estado == EstadoPedido.EnPreparacion);
        var entregado = pedidos.Single(pedido => pedido.Estado == EstadoPedido.Entregado);
        if (preparado.Entrega?.Estado != EstadoPedido.Pendiente
            || entregado.Entrega?.FechaEntrega?.Offset != TimeSpan.Zero
            || entregado.FechaPedido != hoy.AddDays(-1)
            || pedidos.Any(pedido => pedido.Entrega?.Direccion != cliente.Direccion || pedido.Entrega.FechaProgramada < pedido.FechaPedido
                || pedido.Total != 1700 || pedido.Lineas.Single().Asignaciones.Single().LoteId != 12))
            throw new InvalidOperationException("Las entregas de prueba no respetan las fechas, estados o reservas del pedido.");

        var regenerados = EntregasDemostracion.CrearPedidos(hoy.AddDays(7), producto, 13, [cliente]);
        if (!pedidos.Select(pedido => pedido.ClaveConfirmacion).SequenceEqual(regenerados.Select(pedido => pedido.ClaveConfirmacion)))
            throw new InvalidOperationException("Las claves de demostración deben permanecer estables entre reinicios.");
    }
}
