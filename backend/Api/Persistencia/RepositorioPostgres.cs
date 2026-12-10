using Microsoft.EntityFrameworkCore;
using PetaloVerde.Nucleo.Aplicacion.Puertos;
using PetaloVerde.Nucleo.Aplicacion.Resultados;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Persistencia;

internal sealed class RepositorioPostgres(ContextoPiloto baseDatos) : IRepositorioPedidos, IRepositorioCatalogo, IConsultasPiloto
{
    internal const int BLOQUEO_ESCRITURAS = 773210;

    public async Task<T> EjecutarEnTransaccion<T>(Func<Task<T>> operacion, CancellationToken cancelacion)
    {
        await using var transaccion = await baseDatos.Database.BeginTransactionAsync(cancelacion);
        // shortcut: un bloqueo de escritura para el piloto, usar bloqueos por pedido y producto cuando se necesiten escrituras paralelas.
        await baseDatos.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({BLOQUEO_ESCRITURAS})", cancelacion);
        var resultado = await operacion();
        await baseDatos.SaveChangesAsync(cancelacion);
        await transaccion.CommitAsync(cancelacion);
        return resultado;
    }

    private IQueryable<Pedido> ConsultarPedidos() => baseDatos.Pedidos
        .Include(pedido => pedido.Cliente).Include(pedido => pedido.Entrega)
        .Include(pedido => pedido.Lineas).ThenInclude(linea => linea.Producto);

    private IQueryable<Pedido> ConsultarPedidosConAsignaciones() => ConsultarPedidos().Include(pedido => pedido.Lineas).ThenInclude(linea => linea.Asignaciones);

    public Task<Pedido?> BuscarPorClave(Guid claveConfirmacion, CancellationToken cancelacion) =>
        ConsultarPedidosConAsignaciones().SingleOrDefaultAsync(pedido => pedido.ClaveConfirmacion == claveConfirmacion, cancelacion);

    public Task<Pedido?> BuscarPedido(int pedidoId, CancellationToken cancelacion) =>
        ConsultarPedidosConAsignaciones().SingleOrDefaultAsync(pedido => pedido.Id == pedidoId, cancelacion);

    public Task<Cliente?> BuscarCliente(int clienteId, CancellationToken cancelacion) =>
        baseDatos.Clientes.SingleOrDefaultAsync(cliente => cliente.Id == clienteId, cancelacion);

    public async Task<IReadOnlyList<Producto>> BuscarProductos(int[] productosId, CancellationToken cancelacion) =>
        await baseDatos.Productos.Where(producto => productosId.Contains(producto.Id)).ToListAsync(cancelacion);

    public async Task<IReadOnlyList<Lote>> BuscarLotesDisponibles(int[] productosId, CancellationToken cancelacion) =>
        await baseDatos.Lotes.FromSqlInterpolated($"""
            SELECT * FROM "Lotes" WHERE "ProductoId" = ANY ({productosId}) AND "Cantidad" > 0
            ORDER BY "ProductoId", "FechaIngreso", "Id" FOR UPDATE
            """).ToListAsync(cancelacion);

    public async Task<IReadOnlyList<Lote>> BuscarLotes(int[] lotesId, CancellationToken cancelacion) =>
        await baseDatos.Lotes.Where(lote => lotesId.Contains(lote.Id)).ToListAsync(cancelacion);

    public void AgregarPedido(Pedido pedido) => baseDatos.Pedidos.Add(pedido);
    public void EliminarEntrega(Entrega entrega) => baseDatos.Remove(entrega);
    public void AgregarCliente(Cliente cliente) => baseDatos.Clientes.Add(cliente);
    public void AgregarProducto(Producto producto) => baseDatos.Productos.Add(producto);
    public void AgregarLote(Lote lote) => baseDatos.Lotes.Add(lote);
    public void AgregarMerma(Merma merma) => baseDatos.Add(merma);

    public async Task<IReadOnlyList<Cliente>> Clientes(CancellationToken cancelacion) =>
        await baseDatos.Clientes.AsNoTracking().OrderBy(cliente => cliente.Nombre).ToListAsync(cancelacion);

    public async Task<IReadOnlyList<ActividadCliente>> ActividadClientes(DateOnly hasta, CancellationToken cancelacion)
    {
        var desde = hasta.AddDays(-89);
        var clientes = await Clientes(cancelacion);
        var comprados = await baseDatos.Pedidos
            .GroupBy(pedido => pedido.ClienteId)
            .Select(grupo => new
            {
                ClienteId = grupo.Key,
                Pedidos = grupo.Count(),
                Compras = grupo.Count(pedido => pedido.Estado == EstadoPedido.Entregado && pedido.FechaPedido >= desde && pedido.FechaPedido <= hasta),
                Importe = grupo.Sum(pedido => pedido.Estado == EstadoPedido.Entregado && pedido.FechaPedido >= desde && pedido.FechaPedido <= hasta
                    ? pedido.Total : 0m)
            }).ToDictionaryAsync(resumen => resumen.ClienteId, cancelacion);

        return clientes.Select(cliente => comprados.TryGetValue(cliente.Id, out var resumen)
            ? new ActividadCliente(cliente, resumen.Pedidos, resumen.Compras, resumen.Importe)
            : new ActividadCliente(cliente, 0, 0, 0)).ToArray();
    }

    public Task<Cliente?> Cliente(int id, CancellationToken cancelacion) =>
        baseDatos.Clientes.AsNoTracking().SingleOrDefaultAsync(cliente => cliente.Id == id, cancelacion);

    public Task<Pedido?> Pedido(int id, CancellationToken cancelacion) =>
        ConsultarPedidosConAsignaciones().AsNoTracking().SingleOrDefaultAsync(pedido => pedido.Id == id, cancelacion);

    public async Task<IReadOnlyList<Pedido>> PedidosEntregaPendiente(DateOnly fecha, CancellationToken cancelacion) =>
        await baseDatos.Pedidos.AsNoTracking().Include(pedido => pedido.Cliente).Include(pedido => pedido.Entrega)
            .Where(pedido => (pedido.Estado == EstadoPedido.Pendiente || pedido.Estado == EstadoPedido.EnPreparacion || pedido.Estado == EstadoPedido.ListoParaEntrega)
                && pedido.Entrega != null && pedido.Entrega.FechaProgramada == fecha && pedido.Entrega.Estado == EstadoPedido.Pendiente)
            .ToListAsync(cancelacion);

    public Task<IReadOnlyList<Pedido>> EntregasPendientes(DateOnly fecha, CancellationToken cancelacion) =>
        PedidosEntregaPendiente(fecha, cancelacion);

    public async Task<IReadOnlyList<Pedido>> EntregasDeReparto(DateOnly fecha, CancellationToken cancelacion) =>
        await baseDatos.Pedidos.Include(pedido => pedido.Cliente).Include(pedido => pedido.Entrega)
            .Where(pedido => pedido.Entrega != null && (pedido.Entrega.FechaProgramada == fecha
                || pedido.Entrega.VehiculoExpress != null && pedido.Entrega.RegresoBodega == null))
            .ToListAsync(cancelacion);

    public async Task<IReadOnlyList<Pedido>> EntregasProgramadas(DateOnly desde, DateOnly hasta, CancellationToken cancelacion) =>
        await baseDatos.Pedidos.AsNoTracking().Include(pedido => pedido.Cliente).Include(pedido => pedido.Entrega)
            .Where(pedido => pedido.Entrega != null && pedido.Entrega.FechaProgramada >= desde && pedido.Entrega.FechaProgramada <= hasta)
            .ToListAsync(cancelacion);

    public async Task<IReadOnlyList<MovimientoFlor>> Descartes(DateOnly desde, DateOnly hasta, CancellationToken cancelacion) =>
        await (from merma in baseDatos.Set<Merma>()
               join lote in baseDatos.Lotes on merma.LoteId equals lote.Id
               join producto in baseDatos.Productos on lote.ProductoId equals producto.Id
               where producto.Categoria != "Insumos" && merma.FechaRegistro >= desde && merma.FechaRegistro <= hasta
               select new MovimientoFlor(merma.FechaRegistro, merma.Cantidad)).ToListAsync(cancelacion);

    public async Task<IReadOnlyList<MovimientoFlor>> Recepciones(DateOnly desde, DateOnly hasta, CancellationToken cancelacion)
    {
        // El lote guarda lo que queda; lo recibido suma además lo descartado y lo asignado a pedidos vigentes.
        var lotes = await (from lote in baseDatos.Lotes.AsNoTracking()
                           join producto in baseDatos.Productos on lote.ProductoId equals producto.Id
                           where producto.Categoria != "Insumos" && lote.FechaIngreso >= desde && lote.FechaIngreso <= hasta
                           select lote).ToListAsync(cancelacion);
        var ids = lotes.Select(lote => lote.Id).ToArray();
        var descartado = await baseDatos.Set<Merma>().Where(merma => ids.Contains(merma.LoteId))
            .GroupBy(merma => merma.LoteId).Select(grupo => new { grupo.Key, Total = grupo.Sum(merma => merma.Cantidad) })
            .ToDictionaryAsync(fila => fila.Key, fila => fila.Total, cancelacion);
        var asignado = await baseDatos.Pedidos.Where(pedido => pedido.Estado != EstadoPedido.Cancelado)
            .SelectMany(pedido => pedido.Lineas).SelectMany(linea => linea.Asignaciones)
            .Where(asignacion => ids.Contains(asignacion.LoteId))
            .GroupBy(asignacion => asignacion.LoteId).Select(grupo => new { grupo.Key, Total = grupo.Sum(asignacion => asignacion.Cantidad) })
            .ToDictionaryAsync(fila => fila.Key, fila => fila.Total, cancelacion);
        return lotes.Select(lote => new MovimientoFlor(lote.FechaIngreso,
            lote.Cantidad + descartado.GetValueOrDefault(lote.Id) + asignado.GetValueOrDefault(lote.Id))).ToArray();
    }

    public async Task<IReadOnlyList<string>> VehiculosOcupadosExpress(CancellationToken cancelacion) =>
        await baseDatos.Set<Entrega>().AsNoTracking()
            .Where(entrega => entrega.VehiculoExpress != null && entrega.RegresoBodega == null)
            .Select(entrega => entrega.VehiculoExpress!).Distinct().ToListAsync(cancelacion);

    public async Task<IReadOnlyList<Pedido>> Pedidos(DateOnly? desde, DateOnly? hasta, int? clienteId, CancellationToken cancelacion)
    {
        var consulta = ConsultarPedidos().AsNoTracking();
        if (desde is DateOnly inicio)
            consulta = consulta.Where(pedido => pedido.FechaPedido >= inicio);
        if (hasta is DateOnly fin)
            consulta = consulta.Where(pedido => pedido.FechaPedido <= fin);
        if (clienteId is int id)
            consulta = consulta.Where(pedido => pedido.ClienteId == id);
        return await consulta.OrderByDescending(pedido => pedido.FechaPedido).ThenByDescending(pedido => pedido.Id).ToListAsync(cancelacion);
    }

    public async Task<IReadOnlyList<ExistenciaProducto>> Inventario(CancellationToken cancelacion)
    {
        var productos = await baseDatos.Productos.AsNoTracking().OrderBy(producto => producto.Nombre).ToListAsync(cancelacion);
        var lotes = await baseDatos.Lotes.AsNoTracking().OrderBy(lote => lote.FechaIngreso).ThenBy(lote => lote.Id).ToListAsync(cancelacion);
        var agrupados = lotes.ToLookup(lote => lote.ProductoId);
        return productos.Select(producto => new ExistenciaProducto(producto, agrupados[producto.Id].Sum(lote => (long)lote.Cantidad),
            agrupados[producto.Id].ToArray())).ToArray();
    }

    public async Task<IReadOnlyList<ContactoProveedor>> Proveedores(int productoId, CancellationToken cancelacion) =>
        await (from vinculo in baseDatos.Set<ProductoProveedor>()
               join proveedor in baseDatos.Set<Proveedor>() on vinculo.ProveedorId equals proveedor.Id
               where vinculo.ProductoId == productoId
               orderby proveedor.Nombre
               select new ContactoProveedor(proveedor.Nombre, proveedor.Telefono, proveedor.Correo, proveedor.Ubicacion)).ToListAsync(cancelacion);

    public async Task<IReadOnlyList<VentaProductoDia>> VentasPorProducto(DateOnly desde, DateOnly hasta, CancellationToken cancelacion) =>
        await baseDatos.Pedidos.Where(pedido => pedido.Estado == EstadoPedido.Entregado && pedido.FechaPedido >= desde && pedido.FechaPedido <= hasta)
            .SelectMany(pedido => pedido.Lineas.Select(linea => new { pedido.FechaPedido, linea.ProductoId, linea.Cantidad }))
            .GroupBy(linea => new { linea.FechaPedido, linea.ProductoId })
            .Select(grupo => new VentaProductoDia(grupo.Key.FechaPedido, grupo.Key.ProductoId, grupo.Sum(linea => (long)linea.Cantidad)))
            .ToListAsync(cancelacion);

    public async Task<IReadOnlyList<SemanaObservada>> Cobertura(DateOnly desde, CancellationToken cancelacion) =>
        await baseDatos.Cobertura.AsNoTracking().Where(semana => semana.Semana >= desde).ToListAsync(cancelacion);

    public async Task RegistrarSemana(SemanaObservada semana, CancellationToken cancelacion) =>
        await EjecutarEnTransaccion(async () =>
        {
            if (await baseDatos.Cobertura.AnyAsync(elemento => elemento.Semana == semana.Semana, cancelacion))
                throw new ExcepcionNegocio("La cobertura de esa semana ya está registrada.", 409);
            baseDatos.Cobertura.Add(semana);
            return true;
        }, cancelacion);

    public async Task GuardarPronosticos(IReadOnlyList<Pronostico> pronosticos, CancellationToken cancelacion)
    {
        if (pronosticos.Count == 0)
            return;
        await EjecutarEnTransaccion(async () =>
        {
            var primera = pronosticos.Min(pronostico => pronostico.Semana);
            var ultima = pronosticos.Max(pronostico => pronostico.Semana);
            var guardados = await baseDatos.Pronosticos.Where(pronostico => pronostico.Semana >= primera && pronostico.Semana <= ultima)
                .ToDictionaryAsync(pronostico => (pronostico.ProductoId, pronostico.Semana), cancelacion);
            foreach (var pronostico in pronosticos)
            {
                if (guardados.TryGetValue((pronostico.ProductoId, pronostico.Semana), out var existente))
                {
                    existente.Cantidad = pronostico.Cantidad;
                    existente.Corte = pronostico.Corte;
                }
                else
                    baseDatos.Pronosticos.Add(pronostico);
            }
            return true;
        }, cancelacion);
    }
}
