using PetaloVerde.Nucleo.Aplicacion.Puertos;
using PetaloVerde.Nucleo.Aplicacion.Resultados;
using PetaloVerde.Nucleo.Dominio;

internal sealed class ConsultasRutasPrueba(IReadOnlyList<Pedido> pedidos) : IConsultasPiloto
{
    public Task<IReadOnlyList<Pedido>> PedidosEntregaPendiente(DateOnly fecha, CancellationToken cancelacion) =>
        Task.FromResult<IReadOnlyList<Pedido>>(pedidos.Where(pedido => pedido.Entrega?.FechaProgramada == fecha
            && pedido.Entrega.Estado == EstadoPedido.Pendiente
            && (pedido.Estado is EstadoPedido.Pendiente or EstadoPedido.EnPreparacion or EstadoPedido.ListoParaEntrega)).ToArray());

    public Task<IReadOnlyList<Cliente>> Clientes(CancellationToken cancelacion) => throw new NotSupportedException();
    public Task<Cliente?> Cliente(int id, CancellationToken cancelacion) => throw new NotSupportedException();
    public Task<IReadOnlyList<ActividadCliente>> ActividadClientes(DateOnly hasta, CancellationToken cancelacion) => throw new NotSupportedException();
    public Task<Pedido?> Pedido(int id, CancellationToken cancelacion) => throw new NotSupportedException();
    public Task<IReadOnlyList<Pedido>> Pedidos(DateOnly? desde, DateOnly? hasta, int? clienteId, CancellationToken cancelacion) => throw new NotSupportedException();
    public Task<IReadOnlyList<ExistenciaProducto>> Inventario(CancellationToken cancelacion) => throw new NotSupportedException();
    public Task<IReadOnlyList<ContactoProveedor>> Proveedores(int productoId, CancellationToken cancelacion) => throw new NotSupportedException();
    public Task<IReadOnlyList<VentaProductoDia>> VentasPorProducto(DateOnly desde, DateOnly hasta, CancellationToken cancelacion) => throw new NotSupportedException();
    public Task<IReadOnlyList<SemanaObservada>> Cobertura(DateOnly desde, CancellationToken cancelacion) => throw new NotSupportedException();
    public Task RegistrarSemana(SemanaObservada semana, CancellationToken cancelacion) => throw new NotSupportedException();
    public Task GuardarPronosticos(IReadOnlyList<Pronostico> pronosticos, CancellationToken cancelacion) => throw new NotSupportedException();
}
