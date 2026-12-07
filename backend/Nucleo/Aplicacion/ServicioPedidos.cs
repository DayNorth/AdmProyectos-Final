using PetaloVerde.Nucleo.Aplicacion.Puertos;
using PetaloVerde.Nucleo.Aplicacion.Solicitudes;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Nucleo.Aplicacion;

public sealed class ServicioPedidos(IRepositorioPedidos repositorio, TimeProvider reloj)
{
    public Task<Pedido> Confirmar(SolicitudPedido solicitud, CancellationToken cancelacion)
    {
        if (solicitud.ClaveConfirmacion == Guid.Empty)
            throw new ExcepcionNegocio("Falta la clave de confirmación.");

        return repositorio.EjecutarEnTransaccion(async () =>
        {
            var existente = await repositorio.BuscarPorClave(solicitud.ClaveConfirmacion, cancelacion);
            if (existente is not null)
                return existente;
            var cliente = await repositorio.BuscarCliente(solicitud.ClienteId, cancelacion)
                ?? throw new ExcepcionNegocio("Seleccioná un cliente válido.");
            if (solicitud.Elementos is not { Length: > 0 and <= 100 }
                || solicitud.Elementos.Any(elemento => elemento is null || elemento.Cantidad is < 1 or > 100000))
                throw new ExcepcionNegocio("Agregá entre 1 y 100 líneas con cantidades válidas.");

            var elementos = solicitud.Elementos.OfType<ArticuloPedido>().GroupBy(elemento => elemento.ProductoId)
                .OrderBy(grupo => grupo.Key).Select(grupo => new ArticuloPedido(grupo.Key, grupo.Sum(elemento => elemento.Cantidad))).ToArray();
            var productosId = elementos.Select(elemento => elemento.ProductoId).ToArray();
            var productos = (await repositorio.BuscarProductos(productosId, cancelacion)).ToDictionary(producto => producto.Id);
            var lotes = (await repositorio.BuscarLotesDisponibles(productosId, cancelacion)).ToLookup(lote => lote.ProductoId);
            var hoy = Reglas.Hoy(reloj);
            var entrega = CrearEntrega(solicitud.Entrega, hoy);
            var canal = solicitud.Canal switch
            {
                "Local" or "WhatsApp" or "Redes sociales" or "Tienda en línea" => solicitud.Canal,
                _ => throw new ExcepcionNegocio("Seleccioná un canal válido.")
            };

            var lineas = new List<LineaPedido>();
            foreach (var elemento in elementos)
            {
                if (!productos.TryGetValue(elemento.ProductoId, out var producto))
                    throw new ExcepcionNegocio("Uno de los productos ya no está disponible.");
                lineas.Add(AsignarLotes(producto, elemento.Cantidad, lotes[elemento.ProductoId]));
            }

            var pedido = new Pedido
            {
                ClaveConfirmacion = solicitud.ClaveConfirmacion, ClienteId = cliente.Id, Cliente = cliente,
                FechaPedido = hoy, Canal = canal, Lineas = lineas, Entrega = entrega,
                Total = lineas.Sum(linea => linea.PrecioUnitario * linea.Cantidad)
            };
            repositorio.AgregarPedido(pedido);
            return pedido;
        }, cancelacion);
    }

    public Task<Pedido> CambiarEstado(int pedidoId, AccionPedido accion, CancellationToken cancelacion) =>
        repositorio.EjecutarEnTransaccion(async () =>
        {
            var pedido = await repositorio.BuscarPedido(pedidoId, cancelacion)
                ?? throw new ExcepcionNegocio("El pedido no existe.", 404);
            var estadoDestino = accion switch
            {
                AccionPedido.Preparar => EstadoPedido.EnPreparacion,
                AccionPedido.Iniciar => EstadoPedido.EnCamino,
                AccionPedido.Completar => EstadoPedido.Entregado,
                AccionPedido.Cancelar => EstadoPedido.Cancelado,
                _ => throw new ExcepcionNegocio("Acción inválida.")
            };
            if (pedido.Estado == estadoDestino)
                return pedido;

            switch (accion)
            {
                case AccionPedido.Preparar when pedido.Estado == EstadoPedido.Pendiente:
                    break;
                case AccionPedido.Iniciar when pedido.Estado == EstadoPedido.EnPreparacion && pedido.Entrega is not null:
                    pedido.Entrega.Estado = estadoDestino;
                    break;
                case AccionPedido.Completar when pedido.Estado == EstadoPedido.EnCamino && pedido.Entrega is not null:
                    pedido.Entrega.Estado = estadoDestino;
                    pedido.Entrega.FechaEntrega = reloj.GetUtcNow();
                    break;
                case AccionPedido.Completar when pedido.Estado == EstadoPedido.EnPreparacion && pedido.Entrega is null:
                    break;
                case AccionPedido.Cancelar when pedido.Estado is EstadoPedido.Pendiente or EstadoPedido.EnPreparacion:
                    await RestaurarLotes(pedido, cancelacion);
                    if (pedido.Entrega is not null)
                        repositorio.EliminarEntrega(pedido.Entrega);
                    pedido.Entrega = null;
                    break;
                default:
                    throw new ExcepcionNegocio("El estado actual del pedido no permite esa acción.", 409);
            }

            pedido.Estado = estadoDestino;
            return pedido;
        }, cancelacion);

    private static Entrega? CrearEntrega(DatosEntrega? datos, DateOnly hoy)
    {
        if (datos is null)
            return null;
        if (datos.FechaProgramada < hoy || datos.HoraProgramada is null)
            throw new ExcepcionNegocio("Programá una fecha y hora de entrega válidas.");

        return new Entrega
        {
            Direccion = Reglas.Obligatorio(datos.Direccion, 200, "Dirección"),
            FechaProgramada = datos.FechaProgramada, HoraProgramada = datos.HoraProgramada.Value,
            Responsable = Reglas.Obligatorio(datos.Responsable, 100, "Responsable")
        };
    }

    private static LineaPedido AsignarLotes(Producto producto, int cantidad, IEnumerable<Lote> lotes)
    {
        var restante = cantidad;
        var linea = new LineaPedido
        {
            ProductoId = producto.Id, Producto = producto, Cantidad = cantidad, PrecioUnitario = producto.Precio,
            CostoUnitario = producto.CostoUnitario, CostoSimulado = producto.CostoSimulado
        };

        foreach (var lote in lotes.OrderBy(lote => lote.FechaIngreso).ThenBy(lote => lote.Id))
        {
            var consumida = Math.Min(restante, lote.Cantidad);
            lote.Cantidad -= consumida;
            restante -= consumida;
            linea.Asignaciones.Add(new AsignacionLote { LoteId = lote.Id, Cantidad = consumida });
            if (restante == 0)
                return linea;
        }

        throw new ExcepcionNegocio($"Existencias insuficientes para {producto.Nombre}.", 409);
    }

    private async Task RestaurarLotes(Pedido pedido, CancellationToken cancelacion)
    {
        var cantidades = pedido.Lineas.SelectMany(linea => linea.Asignaciones).GroupBy(asignacion => asignacion.LoteId)
            .ToDictionary(grupo => grupo.Key, grupo => grupo.Sum(asignacion => asignacion.Cantidad));
        foreach (var lote in await repositorio.BuscarLotes(cantidades.Keys.ToArray(), cancelacion))
            lote.Cantidad += cantidades[lote.Id];
    }
}
