using PetaloVerde.Nucleo.Aplicacion.Resultados;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Nucleo.Aplicacion.Puertos;

public interface IConsultasPiloto
{
    Task<IReadOnlyList<Cliente>> Clientes(CancellationToken cancelacion);
    Task<Cliente?> Cliente(int id, CancellationToken cancelacion);
    Task<IReadOnlyList<ActividadCliente>> ActividadClientes(DateOnly hasta, CancellationToken cancelacion);
    Task<Pedido?> Pedido(int id, CancellationToken cancelacion);
    Task<IReadOnlyList<Pedido>> PedidosEntregaPendiente(DateOnly fecha, CancellationToken cancelacion);
    Task<IReadOnlyList<Pedido>> Pedidos(DateOnly? desde, DateOnly? hasta, int? clienteId, CancellationToken cancelacion);
    Task<IReadOnlyList<Pedido>> EntregasProgramadas(DateOnly desde, DateOnly hasta, CancellationToken cancelacion);
    // Solo flores y follaje: los insumos no cuentan como merma de flores.
    Task<IReadOnlyList<MovimientoFlor>> Descartes(DateOnly desde, DateOnly hasta, CancellationToken cancelacion);
    Task<IReadOnlyList<MovimientoFlor>> Recepciones(DateOnly desde, DateOnly hasta, CancellationToken cancelacion);
    Task<IReadOnlyList<ExistenciaProducto>> Inventario(CancellationToken cancelacion);
    Task<IReadOnlyList<ContactoProveedor>> Proveedores(int productoId, CancellationToken cancelacion);
    Task<IReadOnlyList<VentaProductoDia>> VentasPorProducto(DateOnly desde, DateOnly hasta, CancellationToken cancelacion);
    Task<IReadOnlyList<SemanaObservada>> Cobertura(DateOnly desde, CancellationToken cancelacion);
    Task RegistrarSemana(SemanaObservada semana, CancellationToken cancelacion);
    Task GuardarPronosticos(IReadOnlyList<Pronostico> pronosticos, CancellationToken cancelacion);
}
