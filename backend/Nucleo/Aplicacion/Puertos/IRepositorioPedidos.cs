using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Nucleo.Aplicacion.Puertos;

public interface IRepositorioPedidos
{
    Task<T> EjecutarEnTransaccion<T>(Func<Task<T>> operacion, CancellationToken cancelacion);
    Task<Pedido?> BuscarPorClave(Guid claveConfirmacion, CancellationToken cancelacion);
    Task<Pedido?> BuscarPedido(int pedidoId, CancellationToken cancelacion);
    Task<IReadOnlyList<Pedido>> EntregasPendientes(DateOnly fecha, CancellationToken cancelacion);
    // Entregas de la fecha y las Express que aún no regresan; quedan rastreadas para poder asignarlas.
    Task<IReadOnlyList<Pedido>> EntregasDeReparto(DateOnly fecha, CancellationToken cancelacion);
    Task<IReadOnlyList<string>> VehiculosOcupadosExpress(CancellationToken cancelacion);
    Task<Cliente?> BuscarCliente(int clienteId, CancellationToken cancelacion);
    Task<IReadOnlyList<Producto>> BuscarProductos(int[] productosId, CancellationToken cancelacion);
    Task<IReadOnlyList<Lote>> BuscarLotesDisponibles(int[] productosId, CancellationToken cancelacion);
    Task<IReadOnlyList<Lote>> BuscarLotes(int[] lotesId, CancellationToken cancelacion);
    void AgregarPedido(Pedido pedido);
    void EliminarEntrega(Entrega entrega);
}
