using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Nucleo.Aplicacion.Puertos;

public interface IRepositorioCatalogo
{
    Task<T> EjecutarEnTransaccion<T>(Func<Task<T>> operacion, CancellationToken cancelacion);
    Task<IReadOnlyList<Producto>> BuscarProductos(int[] productosId, CancellationToken cancelacion);
    Task<IReadOnlyList<Lote>> BuscarLotes(int[] lotesId, CancellationToken cancelacion);
    void AgregarCliente(Cliente cliente);
    void AgregarProducto(Producto producto);
    void AgregarLote(Lote lote);
    void AgregarMerma(Merma merma);
}
