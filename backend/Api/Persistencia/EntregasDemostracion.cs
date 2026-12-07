using Microsoft.EntityFrameworkCore;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Persistencia;

internal static class EntregasDemostracion
{
    private static readonly (Guid Clave, EstadoPedido Estado, int Dias, TimeOnly Hora, string Responsable, string Canal)[] EJEMPLOS =
    [
        (new Guid("eb737060-8ea1-4257-9839-35eea202cb76"), EstadoPedido.Pendiente, 1, new(10, 0), "Sofía · Ruta oeste", "WhatsApp"),
        (new Guid("a100fc2b-f695-4d5b-b97f-49e7042228fe"), EstadoPedido.EnPreparacion, 0, new(15, 0), "Daniel · Ruta este", "Local"),
        (new Guid("24b00341-78a0-4509-bb48-34f78f483926"), EstadoPedido.EnCamino, 0, new(13, 30), "Sofía · Ruta oeste", "Redes sociales"),
        (new Guid("46b1a688-07eb-4ccb-8d78-7f21c78b8189"), EstadoPedido.Entregado, -1, new(11, 0), "Daniel · Ruta este", "Tienda en línea")
    ];
    private const int UNIDADES_POR_PEDIDO = 2;

    internal static IEnumerable<Guid> ClavesPedidos() => EJEMPLOS.Select(ejemplo => ejemplo.Clave);

    internal static async Task Completar(ContextoPiloto baseDatos, DateOnly hoy)
    {
        var claveInicial = EJEMPLOS[0].Clave;
        if (await baseDatos.Pedidos.AnyAsync(pedido => pedido.ClaveConfirmacion == claveInicial))
            return;

        var producto = await baseDatos.Productos.FirstOrDefaultAsync(registro => registro.Nombre == "Eucalipto");
        string[] correos = ["ana@example.test", "laura.rojas@example.test", "lucia.mora@example.test", "diego.vargas@example.test"];
        var clientes = await baseDatos.Clientes.Where(cliente => correos.Contains(cliente.Correo))
            .OrderBy(cliente => cliente.Correo).ToListAsync();
        if (producto is null || clientes.Count == 0)
            return;

        // El lote ya está reservado en su totalidad por estos pedidos de demostración.
        var lote = new Lote { ProductoId = producto.Id, FechaIngreso = hoy.AddDays(-2), Cantidad = 0 };
        baseDatos.Lotes.Add(lote);
        await baseDatos.SaveChangesAsync();
        baseDatos.Pedidos.AddRange(CrearPedidos(hoy, producto, lote.Id, clientes));
    }

    internal static IReadOnlyList<Pedido> CrearPedidos(DateOnly hoy, Producto producto, int loteId, IReadOnlyList<Cliente> clientes) =>
        EJEMPLOS.Select((ejemplo, indice) =>
        {
            var cliente = clientes[indice % clientes.Count];
            var fechaProgramada = hoy.AddDays(ejemplo.Dias);
            return new Pedido
            {
                ClaveConfirmacion = ejemplo.Clave, ClienteId = cliente.Id, Canal = ejemplo.Canal,
                FechaPedido = ejemplo.Dias < 0 ? fechaProgramada : hoy,
                Estado = ejemplo.Estado, Total = UNIDADES_POR_PEDIDO * producto.Precio,
                Lineas =
                [
                    new LineaPedido
                    {
                        ProductoId = producto.Id, Cantidad = UNIDADES_POR_PEDIDO, PrecioUnitario = producto.Precio,
                        Asignaciones = [new AsignacionLote { LoteId = loteId, Cantidad = UNIDADES_POR_PEDIDO }]
                    }
                ],
                Entrega = new Entrega
                {
                    Direccion = cliente.Direccion, FechaProgramada = fechaProgramada, HoraProgramada = ejemplo.Hora,
                    Responsable = ejemplo.Responsable,
                    Estado = ejemplo.Estado == EstadoPedido.EnPreparacion ? EstadoPedido.Pendiente : ejemplo.Estado,
                    FechaEntrega = ejemplo.Estado == EstadoPedido.Entregado
                        ? new DateTimeOffset(fechaProgramada.ToDateTime(ejemplo.Hora), TimeSpan.FromHours(-6)).AddMinutes(12).ToUniversalTime()
                        : null
                }
            };
        }).ToArray();
}
