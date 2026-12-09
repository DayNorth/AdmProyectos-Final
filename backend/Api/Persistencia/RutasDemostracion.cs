using Microsoft.EntityFrameworkCore;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Persistencia;

internal static class RutasDemostracion
{
    private const int DIAS_AGENDA = 7;
    private static readonly (Guid Clave, string Direccion, double Latitud, double Longitud, TimeOnly Programada, TimeOnly Inicio, TimeOnly Fin)[] PARADAS =
    [
        (new("f515ffef-356f-423a-91e1-afae54df76e3"), "Sector oeste, Cartago (ejemplo)", 9.864, -83.947, new(8, 30), new(8, 30), new(9, 0)),
        (new("9dd32481-81f3-49d9-985c-a995d675f471"), "Sector este, Cartago (ejemplo)", 9.868, -83.893, new(8, 30), new(8, 30), new(9, 0)),
        (new("9451c75f-deb5-4e5e-a508-2a11939e668b"), "Sector norte, Cartago (ejemplo)", 9.884, -83.937, new(9, 0), new(9, 0), new(9, 30)),
        (new("1bd24479-b2e0-43e7-9be9-28df1f01138d"), "Sector sur, Cartago (ejemplo)", 9.845, -83.907, new(9, 0), new(9, 0), new(9, 30))
    ];

    private static readonly (Guid Clave, string Direccion, double Latitud, double Longitud, TimeOnly Programada, TimeOnly Inicio, TimeOnly Fin)[] PARADAS_COMPARACION =
    [
        (new("4a023b34-5b68-4e57-9c16-baf46cd614da"), "Guadalupe, Cartago · Demo comparativa", 9.875, -83.946, new(8, 30), new(8, 30), new(11, 30)),
        (new("8b47ad0b-e8aa-4bca-91c7-e5ecb6fc9e3d"), "Dulce Nombre, Cartago · Demo comparativa", 9.842, -83.881, new(8, 45), new(8, 30), new(11, 30)),
        (new("d1f29fc4-a458-4082-84fa-224b7cc7fe53"), "Corralillo, Cartago · Demo comparativa", 9.838, -83.956, new(9, 0), new(8, 30), new(11, 30)),
        (new("e56a5057-d77c-4366-9a77-2505543dfb93"), "Llanos de Santa Lucía · Demo comparativa", 9.861, -83.861, new(9, 15), new(8, 30), new(11, 30)),
        (new("4cc80b4e-98a0-4ec4-849f-9c694e560708"), "Tejar, El Guarco · Demo comparativa", 9.851, -83.932, new(9, 30), new(8, 30), new(11, 30)),
        (new("115882db-436d-4679-ade5-b56dddc192d0"), "Paraíso centro · Demo comparativa", 9.837, -83.866, new(9, 45), new(8, 30), new(11, 30)),
        (new("3a3be8ed-d5f0-4133-84df-9e23317cb11f"), "San Nicolás, Cartago · Demo comparativa", 9.891, -83.941, new(10, 0), new(8, 30), new(11, 30)),
        (new("51fb51ba-9dfc-40cd-ae36-73978cca3901"), "Cocorí, Cartago · Demo comparativa", 9.851, -83.899, new(10, 15), new(8, 30), new(11, 30))
    ];

    internal static IEnumerable<Guid> ClavesPedidos() =>
        PARADAS.Concat(PARADAS_COMPARACION).Select(parada => parada.Clave);

    internal static async Task Completar(ContextoPiloto baseDatos, DateOnly hoy)
    {
        var producto = await baseDatos.Productos.FirstOrDefaultAsync(registro => registro.Nombre == "Eucalipto");
        string[] correos = ["ana@example.test", "laura.rojas@example.test", "lucia.mora@example.test", "diego.vargas@example.test"];
        var clientes = await baseDatos.Clientes.Where(cliente => correos.Contains(cliente.Correo))
            .OrderBy(cliente => cliente.Id).ToListAsync();
        if (producto is null || clientes.Count == 0)
            return;

        var agenda = CrearAgenda(hoy, producto, clientes);
        var claves = agenda.Select(pedido => pedido.ClaveConfirmacion).ToArray();
        var existentes = (await baseDatos.Pedidos.Where(pedido => claves.Contains(pedido.ClaveConfirmacion))
            .Select(pedido => pedido.ClaveConfirmacion).ToListAsync()).ToHashSet();
        var nuevos = agenda.Where(pedido => !existentes.Contains(pedido.ClaveConfirmacion)).ToArray();
        if (nuevos.Length == 0)
            return;

        // El lote se dedica por completo a los pedidos de esta demostración.
        var lote = new Lote { ProductoId = producto.Id, FechaIngreso = hoy, Cantidad = 0 };
        baseDatos.Lotes.Add(lote);
        await baseDatos.SaveChangesAsync();
        foreach (var pedido in nuevos)
        {
            var linea = pedido.Lineas.Single();
            linea.Asignaciones.Add(new AsignacionLote { LoteId = lote.Id, Cantidad = linea.Cantidad });
        }
        baseDatos.Pedidos.AddRange(nuevos);
    }

    internal static Pedido[] CrearAgenda(DateOnly hoy, Producto producto, IReadOnlyList<Cliente> clientes) =>
        Enumerable.Range(0, DIAS_AGENDA).Select(hoy.AddDays)
            .SelectMany(fecha => FranjaReparto.REGULARES.SelectMany((franja, indice) =>
                CrearPedidos(hoy, producto, null, clientes, comparativa: true, fechaAgenda: fecha, franja: franja, serie: indice + 1))
                .Concat(CrearPedidos(hoy, producto, null, clientes, comparativa: true, fechaAgenda: fecha,
                    franja: FranjaReparto.Resolver(FranjaReparto.EXPRESS, null, null), serie: 4)))
            .Concat(EntregasDemostracion.CrearSeguimientoDeHoy(hoy, producto, clientes))
            .ToArray();

    internal static IReadOnlyList<Pedido> CrearPedidos(DateOnly hoy, Producto producto, int? loteId, IReadOnlyList<Cliente> clientes,
        bool comparativa = false, DateOnly? fechaAgenda = null, FranjaReparto? franja = null, int serie = 0) =>
        (comparativa ? PARADAS_COMPARACION : PARADAS).Take(franja?.Codigo == FranjaReparto.EXPRESS ? 1 : franja is not null ? 4 : 8)
        .Select((parada, indice) => new Pedido
        {
            ClaveConfirmacion = fechaAgenda is DateOnly fecha ? ClavePorFecha(parada.Clave, fecha, serie) : parada.Clave,
            Cliente = clientes[indice % clientes.Count], ClienteId = clientes[indice % clientes.Count].Id,
            FechaPedido = hoy, Canal = "WhatsApp", Estado = EstadoPedido.ListoParaEntrega, Total = producto.Precio,
            Lineas = [new LineaPedido
            {
                ProductoId = producto.Id, Cantidad = 1, PrecioUnitario = producto.Precio,
                CostoUnitario = CostosDemostracion.Calcular(producto.Nombre, producto.Categoria, hoy), CostoSimulado = true,
                Asignaciones = loteId is int id ? [new AsignacionLote { LoteId = id, Cantidad = 1 }] : []
            }],
            Entrega = new Entrega
            {
                Direccion = parada.Direccion, FechaProgramada = fechaAgenda ?? hoy.AddDays(comparativa ? 2 : 1),
                HoraProgramada = franja?.Inicio.AddMinutes(indice * 15) ?? parada.Programada,
                Responsable = franja?.Codigo == FranjaReparto.EXPRESS ? Entrega.SIN_ASIGNAR : indice % 2 == 0 ? "Sofía · Despacho" : "Daniel · Despacho",
                Estado = EstadoPedido.Pendiente, Latitud = parada.Latitud, Longitud = parada.Longitud,
                VentanaInicio = franja?.Inicio ?? parada.Inicio, VentanaFin = franja?.Fin ?? parada.Fin,
                Franja = franja?.Codigo
            }
        }).ToArray();

    internal static Guid ClavePorFecha(Guid clave, DateOnly fecha, int serie = 0)
    {
        Span<byte> datos = stackalloc byte[20];
        clave.TryWriteBytes(datos);
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(datos[16..], fecha.DayNumber);
        if (serie == 0) return new Guid(System.Security.Cryptography.SHA256.HashData(datos)[..16]);
        Span<byte> nuevaSerie = stackalloc byte[24];
        datos.CopyTo(nuevaSerie);
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(nuevaSerie[20..], serie);
        return new Guid(System.Security.Cryptography.SHA256.HashData(nuevaSerie)[..16]);
    }
}
