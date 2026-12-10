using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Persistencia;

internal static class EntregasDemostracion
{
    private static readonly (Guid Clave, EstadoPedido Estado, int Dias, TimeOnly Hora, string Vehiculo, string Canal)[] EJEMPLOS =
    [
        (new Guid("eb737060-8ea1-4257-9839-35eea202cb76"), EstadoPedido.Pendiente, 1, new(10, 0), "Carro", "WhatsApp"),
        (new Guid("a100fc2b-f695-4d5b-b97f-49e7042228fe"), EstadoPedido.EnPreparacion, 0, new(15, 0), "Motocicleta", "Local"),
        (new Guid("24b00341-78a0-4509-bb48-34f78f483926"), EstadoPedido.EnCamino, 0, new(13, 30), "Carro", "Redes sociales"),
        (new Guid("46b1a688-07eb-4ccb-8d78-7f21c78b8189"), EstadoPedido.Entregado, -1, new(11, 0), "Motocicleta", "Tienda en línea")
    ];
    private const int UNIDADES_POR_PEDIDO = 2;

    internal static IEnumerable<Guid> ClavesPedidos() => EJEMPLOS.Select(ejemplo => ejemplo.Clave);

    internal static IEnumerable<Pedido> CrearSeguimientoDeHoy(DateOnly hoy, Producto producto, IReadOnlyList<Cliente> clientes) =>
        CrearPedidos(hoy, producto, null, clientes, seguimientoDeHoy: true);

    internal static IReadOnlyList<Pedido> CrearPedidos(DateOnly hoy, Producto producto, int? loteId, IReadOnlyList<Cliente> clientes,
        bool seguimientoDeHoy = false) =>
        EJEMPLOS.Where(ejemplo => !seguimientoDeHoy || ejemplo.Estado is EstadoPedido.EnCamino or EstadoPedido.Entregado)
        .Select((ejemplo, indice) =>
        {
            var cliente = clientes[indice % clientes.Count];
            var fechaProgramada = seguimientoDeHoy ? hoy : hoy.AddDays(ejemplo.Dias);
            return new Pedido
            {
                ClaveConfirmacion = seguimientoDeHoy ? RutasDemostracion.ClavePorFecha(ejemplo.Clave, hoy) : ejemplo.Clave,
                ClienteId = cliente.Id, Canal = ejemplo.Canal,
                FechaPedido = ejemplo.Dias < 0 ? fechaProgramada : hoy,
                Estado = ejemplo.Estado, Total = UNIDADES_POR_PEDIDO * producto.Precio,
                Lineas =
                [
                    new LineaPedido
                    {
                        ProductoId = producto.Id, Cantidad = UNIDADES_POR_PEDIDO, PrecioUnitario = producto.Precio,
                        CostoUnitario = CostosDemostracion.Calcular(producto.Nombre, producto.Categoria, hoy), CostoSimulado = true,
                        Asignaciones = loteId is int id ? [new AsignacionLote { LoteId = id, Cantidad = UNIDADES_POR_PEDIDO }] : []
                    }
                ],
                Entrega = new Entrega
                {
                    Direccion = cliente.Direccion, FechaProgramada = fechaProgramada, HoraProgramada = ejemplo.Hora,
                    Franja = FranjaReparto.BuscarPorHora(ejemplo.Hora).Codigo,
                    // Lo que ya salió tiene vehículo; el resto lo asigna el sistema.
                    Vehiculo = YaSalio(ejemplo.Estado) ? ejemplo.Vehiculo : null,
                    Responsable = YaSalio(ejemplo.Estado) ? "Repartidor " + ejemplo.Vehiculo : Entrega.SIN_ASIGNAR,
                    Estado = ejemplo.Estado == EstadoPedido.EnPreparacion ? EstadoPedido.Pendiente : ejemplo.Estado,
                    FechaEntrega = ejemplo.Estado == EstadoPedido.Entregado
                        ? new DateTimeOffset(fechaProgramada.ToDateTime(ejemplo.Hora), TimeSpan.FromHours(-6)).AddMinutes(12).ToUniversalTime()
                        : null
                }
            };
        }).ToArray();

    private static bool YaSalio(EstadoPedido estado) => estado is EstadoPedido.EnCamino or EstadoPedido.Entregado;
}
