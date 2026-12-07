using Microsoft.EntityFrameworkCore;
using PetaloVerde.Nucleo.Aplicacion;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Persistencia;

internal static class ReportesDemostracion
{
    private const int DIAS_HISTORIAL = 120;
    private static readonly Guid CLAVE_PRIMER_PEDIDO = new("63ecff2e-e3ef-408a-92b7-40316cd1218a");
    private static readonly string[] CORREOS =
    [
        "ana@example.test", "laura.rojas@example.test", "andres.jimenez@example.test",
        "lucia.mora@example.test", "diego.vargas@example.test", "sofia.salas@example.test"
    ];
    private static readonly string[] CANALES = ["Local", "Local", "WhatsApp", "WhatsApp", "Redes sociales", "Tienda en línea"];

    internal static async Task Completar(ContextoPiloto baseDatos, DateOnly hoy)
    {
        if (await baseDatos.Pedidos.AnyAsync(pedido => pedido.ClaveConfirmacion == CLAVE_PRIMER_PEDIDO))
            return;

        var clientes = await baseDatos.Clientes.Where(cliente => CORREOS.Contains(cliente.Correo))
            .OrderBy(cliente => cliente.Correo).ToListAsync();
        if (clientes.Count == 0)
            return;

        var inicio = hoy.AddDays(-DIAS_HISTORIAL);
        var verificadas = (await baseDatos.Cobertura
            .Where(semana => semana.Semana >= Reglas.Lunes(inicio) && semana.Semana < hoy && semana.Origen == "Registro operativo verificado")
            .Select(semana => semana.Semana).ToListAsync()).ToHashSet();
        var dias = Enumerable.Range(0, DIAS_HISTORIAL).Select(inicio.AddDays)
            .Where(fecha => !verificadas.Contains(Reglas.Lunes(fecha))).ToArray();
        if (dias.Length == 0)
            return;

        var catalogo = CrearCatalogo(dias[0]);
        var nombres = catalogo.Select(producto => producto.Nombre).ToArray();
        var coincidencias = await baseDatos.Productos.Where(producto => nombres.Contains(producto.Nombre))
            .OrderBy(producto => producto.Id).ToListAsync();
        var existentes = coincidencias.GroupBy(producto => producto.Nombre)
            .ToDictionary(grupo => grupo.Key, grupo => grupo.First());
        var nuevos = catalogo.Where(producto => !existentes.ContainsKey(producto.Nombre)).ToArray();
        baseDatos.Productos.AddRange(nuevos);
        await baseDatos.SaveChangesAsync();

        baseDatos.Lotes.AddRange(nuevos.Select(producto => new Lote
        {
            ProductoId = producto.Id, FechaIngreso = hoy.AddDays(-2), Cantidad = producto.StockMinimo + 5
        }));
        var productos = catalogo.Select(producto => existentes.GetValueOrDefault(producto.Nombre, producto)).ToArray();
        baseDatos.Pedidos.AddRange(CrearPedidos(dias, clientes, productos));
    }

    internal static Producto[] CrearCatalogo(DateOnly inicio) =>
    [
        new() { Nombre = "Ramo mixto de temporada", Categoria = "Ramos", Descripcion = "Ramo de flores surtidas con envoltura", Precio = 18500, StockMinimo = 3, DisponibleDesde = inicio },
        new() { Nombre = "Arreglo de mesa en base cerámica", Categoria = "Arreglos", Descripcion = "Arreglo floral para reuniones y celebraciones", Precio = 28500, StockMinimo = 2, DisponibleDesde = inicio },
        new() { Nombre = "Orquídea en maceta", Categoria = "Plantas", Descripcion = "Orquídea con maceta y tarjeta de cuidados", Precio = 18000, StockMinimo = 2, DisponibleDesde = inicio },
        new() { Nombre = "Tarjeta ilustrada", Categoria = "Complementos", Descripcion = "Tarjeta para mensaje personalizado", Precio = 1500, StockMinimo = 5, DisponibleDesde = inicio },
        new() { Nombre = "Caja de chocolates", Categoria = "Complementos", Descripcion = "Chocolates surtidos para acompañar un regalo", Precio = 6500, StockMinimo = 4, DisponibleDesde = inicio }
    ];

    internal static IEnumerable<Pedido> CrearPedidos(IReadOnlyList<DateOnly> dias, IReadOnlyList<Cliente> clientes, IReadOnlyList<Producto> productos)
    {
        var principales = productos.Where(producto => producto.Categoria != "Complementos").ToArray();
        var complementos = productos.Where(producto => producto.Categoria == "Complementos").ToArray();
        var primerPedido = true;

        foreach (var fecha in dias)
        {
            var azar = new Random(fecha.DayNumber);
            var finDeSemana = fecha.DayOfWeek is DayOfWeek.Friday or DayOfWeek.Saturday;
            var temporada = CalendarioDemanda.Temporada(Reglas.Lunes(fecha)) is not null;
            var cantidadPedidos = fecha.DayOfWeek == DayOfWeek.Sunday ? azar.Next(0, 2) : azar.Next(1, 3);
            cantidadPedidos += (finDeSemana ? 1 : 0) + (temporada ? 2 : 0);
            if (primerPedido && cantidadPedidos == 0)
                cantidadPedidos = 1;

            for (var indice = 0; indice < cantidadPedidos; indice++)
            {
                var principal = azar.Next(100) < 55 ? principales[0] : principales[azar.Next(1, principales.Length)];
                var cantidad = azar.Next(100) < (temporada ? 30 : 12) ? azar.Next(2, 4) : 1;
                var lineas = new List<LineaPedido> { CrearLinea(principal, cantidad) };
                if (azar.Next(100) < 65)
                    lineas.Add(CrearLinea(complementos[azar.Next(complementos.Length)], cantidad));

                yield return new Pedido
                {
                    ClaveConfirmacion = primerPedido ? CLAVE_PRIMER_PEDIDO : Guid.NewGuid(),
                    ClienteId = clientes[azar.Next(clientes.Count)].Id,
                    FechaPedido = fecha,
                    Canal = CANALES[azar.Next(CANALES.Length)],
                    Estado = EstadoPedido.Entregado,
                    Total = lineas.Sum(linea => linea.Cantidad * linea.PrecioUnitario),
                    Lineas = lineas
                };
                primerPedido = false;
            }
        }
    }

    private static LineaPedido CrearLinea(Producto producto, int cantidad) => new()
    {
        Producto = producto, ProductoId = producto.Id, Cantidad = cantidad, PrecioUnitario = producto.Precio
    };
}
