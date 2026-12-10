using PetaloVerde.Nucleo.Aplicacion.Puertos;
using PetaloVerde.Nucleo.Dominio;

internal sealed class RepositorioPedidosPrueba(DateOnly hoy) : IRepositorioPedidos
{
    public Producto[] Productos { get; } =
    [
        new Producto { Id = 1, Nombre = "Peonías", Categoria = "Flores", Descripcion = "", Precio = 2000, StockMinimo = 10 },
        new Producto { Id = 2, Nombre = "Arreglo", Categoria = "Arreglos", Descripcion = "", Precio = 3500 }
    ];
    public Lote[] Lotes { get; } =
    [
        new Lote { Id = 1, ProductoId = 1, Cantidad = 5, FechaIngreso = hoy.AddDays(-2) },
        new Lote { Id = 2, ProductoId = 1, Cantidad = 6, FechaIngreso = hoy.AddDays(-1) },
        new Lote { Id = 3, ProductoId = 2, Cantidad = 1, FechaIngreso = hoy }
    ];
    private readonly Cliente cliente = new() { Id = 1, Nombre = "Ana", Correo = "ana@example.test", Telefono = "1", Direccion = "" };
    private readonly List<Pedido> pedidos = [];

    public Task<T> EjecutarEnTransaccion<T>(Func<Task<T>> operacion, CancellationToken cancelacion) => operacion();
    public Task<Cliente?> BuscarCliente(int id, CancellationToken cancelacion) => Task.FromResult<Cliente?>(id == cliente.Id ? cliente : null);
    public Task<Pedido?> BuscarPorClave(Guid clave, CancellationToken cancelacion) => Task.FromResult(pedidos.SingleOrDefault(pedido => pedido.ClaveConfirmacion == clave));
    public Task<Pedido?> BuscarPedido(int id, CancellationToken cancelacion) => Task.FromResult(pedidos.SingleOrDefault(pedido => pedido.Id == id));
    public Task<IReadOnlyList<Pedido>> EntregasPendientes(DateOnly fecha, CancellationToken cancelacion) =>
        Task.FromResult<IReadOnlyList<Pedido>>(pedidos.Where(pedido => pedido.Entrega is { Estado: EstadoPedido.Pendiente } entrega
            && entrega.FechaProgramada == fecha && pedido.Estado is EstadoPedido.Pendiente or EstadoPedido.EnPreparacion or EstadoPedido.ListoParaEntrega).ToArray());
    public Task<IReadOnlyList<Pedido>> EntregasDeReparto(DateOnly fecha, CancellationToken cancelacion) =>
        Task.FromResult<IReadOnlyList<Pedido>>(pedidos.Where(pedido => pedido.Entrega is { } entrega
            && (entrega.FechaProgramada == fecha || entrega is { VehiculoExpress: not null, RegresoBodega: null })).ToArray());
    public Task<IReadOnlyList<string>> VehiculosOcupadosExpress(CancellationToken cancelacion) =>
        Task.FromResult<IReadOnlyList<string>>(pedidos.Select(pedido => pedido.Entrega)
            .Where(entrega => entrega is { VehiculoExpress: not null, RegresoBodega: null })
            .Select(entrega => entrega!.VehiculoExpress!).Distinct().ToArray());
    public Task<IReadOnlyList<Producto>> BuscarProductos(int[] ids, CancellationToken cancelacion) =>
        Task.FromResult<IReadOnlyList<Producto>>(Productos.Where(producto => ids.Contains(producto.Id)).ToArray());
    public Task<IReadOnlyList<Lote>> BuscarLotesDisponibles(int[] ids, CancellationToken cancelacion) =>
        Task.FromResult<IReadOnlyList<Lote>>(Lotes.Where(lote => ids.Contains(lote.ProductoId) && lote.Cantidad > 0).Reverse().ToArray());
    public Task<IReadOnlyList<Lote>> BuscarLotes(int[] ids, CancellationToken cancelacion) =>
        Task.FromResult<IReadOnlyList<Lote>>(Lotes.Where(lote => ids.Contains(lote.Id)).ToArray());
    public void AgregarPedido(Pedido pedido) { pedido.Id = pedidos.Count + 1; pedidos.Add(pedido); }
    public void EliminarEntrega(Entrega entrega) { }
}
