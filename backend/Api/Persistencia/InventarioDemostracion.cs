using Microsoft.EntityFrameworkCore;
using PetaloVerde.Nucleo.Aplicacion;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Persistencia;

internal static class InventarioDemostracion
{
    internal static readonly Guid CLAVE_RETIRO = new("7ae98e50-66b6-4d56-8db4-d57581d9bcb4");

    internal static async Task Completar(ContextoPiloto baseDatos, DateOnly hoy)
    {
        if (await baseDatos.Pedidos.AnyAsync(pedido => pedido.ClaveConfirmacion == CLAVE_RETIRO))
            return;

        var corte = Reglas.Lunes(hoy);
        var semanas = await baseDatos.Cobertura
            .Where(semana => semana.Semana < corte && (semana.Origen == HistoricoDemostracion.ORIGEN || semana.Origen == "Histórico ficticio"))
            .OrderBy(semana => semana.Semana).Select(semana => semana.Semana).ToListAsync();
        var catalogo = CrearCatalogo(semanas.Count == 0 ? hoy : semanas[0], hoy);
        var nombres = catalogo.Select(producto => producto.Nombre).ToArray();
        var existentes = await baseDatos.Productos.Where(producto => nombres.Contains(producto.Nombre))
            .Select(producto => producto.Nombre).ToListAsync();
        var nuevos = catalogo.Where(producto => !existentes.Contains(producto.Nombre)).ToArray();
        if (nuevos.Length == 0)
            return;

        var clientes = await ClientesInventarioDemostracion.Cargar(baseDatos);
        baseDatos.Productos.AddRange(nuevos);
        await baseDatos.SaveChangesAsync();

        var existencias = nuevos.SelectMany(producto => CrearLotes(producto, hoy)).ToArray();
        baseDatos.Lotes.AddRange(existencias.Select(entrada => entrada.Lote));
        await baseDatos.SaveChangesAsync();

        foreach (var entrada in existencias.Where(entrada => entrada.Merma > 0))
        {
            baseDatos.Add(new Merma
            {
                LoteId = entrada.Lote.Id, Cantidad = entrada.Merma,
                FechaRegistro = entrada.Lote.FechaIngreso.AddDays(2), Motivo = entrada.Motivo!
            });
        }

        if (clientes.Count > 0)
        {
            baseDatos.Pedidos.AddRange(CrearHistorico(semanas, nuevos, clientes));
            var retiro = existencias.FirstOrDefault(entrada => entrada.Lote.Cantidad >= 6);
            if (retiro.Lote is not null)
                baseDatos.Pedidos.Add(CrearRetiro(hoy, clientes[0], nuevos.Single(producto => producto.Id == retiro.Lote.ProductoId), retiro.Lote));
        }
    }

    internal static Producto[] CrearCatalogo(DateOnly inicio, DateOnly hoy) =>
    [
        new() { Nombre = "Rosas rojas", Categoria = "Flores de corte", Descripcion = "Rosa roja de tallo largo, precio por tallo", Precio = 1750, StockMinimo = 24, DisponibleDesde = inicio },
        new() { Nombre = "Hortensias azules", Categoria = "Flores de corte", Descripcion = "Hortensia hidratada, precio por tallo", Precio = 2200, StockMinimo = 12, DisponibleDesde = inicio },
        new() { Nombre = "Girasoles", Categoria = "Flores de corte", Descripcion = "Girasol de corte, precio por tallo", Precio = 1300, StockMinimo = 10, DisponibleDesde = inicio },
        new() { Nombre = "Tulipanes blancos", Categoria = "Flores de corte", Descripcion = "Tulipán de temporada, precio por tallo", Precio = 2400, StockMinimo = 8, DisponibleDesde = hoy.AddDays(-7) },
        new() { Nombre = "Gypsophila blanca", Categoria = "Follaje", Descripcion = "Rama de relleno floral, precio por manojo", Precio = 1050, StockMinimo = 10, DisponibleDesde = inicio },
        new() { Nombre = "Ruscus verde", Categoria = "Follaje", Descripcion = "Follaje para bouquet, precio por rama", Precio = 650, StockMinimo = 8, DisponibleDesde = inicio },
        new() { Nombre = "Jarrón de vidrio", Categoria = "Insumos", Descripcion = "Jarrón transparente de 22 cm", Precio = 4500, StockMinimo = 4, DisponibleDesde = inicio },
        new() { Nombre = "Cinta de yute", Categoria = "Insumos", Descripcion = "Rollo de cinta decorativa de 5 m", Precio = 1800, StockMinimo = 5, DisponibleDesde = inicio }
    ];

    internal static IEnumerable<(Lote Lote, int Merma, string? Motivo)> CrearLotes(Producto producto, DateOnly hoy)
    {
        (int Antiguedad, int Ingresadas, int Merma, string? Motivo)[] entradas = producto.Nombre switch
        {
            "Rosas rojas" => [(4, 18, 0, null), (1, 36, 0, null)],
            "Hortensias azules" => [(5, 6, 2, "Tallos deshidratados en revisión de bodega"), (2, 5, 0, null)],
            "Girasoles" => [(6, 5, 5, "Flores descartadas por deterioro"), (1, 13, 0, null)],
            "Tulipanes blancos" => [(6, 4, 4, "Pérdida de firmeza al cierre del lote")],
            "Gypsophila blanca" => [(4, 12, 0, null), (1, 20, 0, null)],
            "Ruscus verde" => [(5, 8, 0, null), (2, 16, 0, null)],
            "Jarrón de vidrio" => [(14, 8, 1, "Jarrón quebrado durante la recepción"), (3, 11, 0, null)],
            _ => [(8, 14, 0, null)]
        };

        return entradas.Select(entrada => (new Lote
        {
            ProductoId = producto.Id, FechaIngreso = hoy.AddDays(-entrada.Antiguedad), Cantidad = entrada.Ingresadas - entrada.Merma
        }, entrada.Merma, entrada.Motivo));
    }

    internal static Pedido CrearRetiro(DateOnly hoy, Cliente cliente, Producto producto, Lote lote)
    {
        const int CANTIDAD_RETIRO = 6;
        lote.Cantidad -= CANTIDAD_RETIRO;
        return new Pedido
        {
            ClaveConfirmacion = CLAVE_RETIRO, ClienteId = cliente.Id, FechaPedido = hoy, Canal = "WhatsApp",
            Estado = EstadoPedido.ListoParaEntrega, Total = producto.Precio * CANTIDAD_RETIRO,
            Lineas =
            [
                new LineaPedido
                {
                    ProductoId = producto.Id, Cantidad = CANTIDAD_RETIRO, PrecioUnitario = producto.Precio,
                    Asignaciones = [new AsignacionLote { LoteId = lote.Id, Cantidad = CANTIDAD_RETIRO }]
                }
            ]
        };
    }

    internal static IEnumerable<Pedido> CrearHistorico(IEnumerable<DateOnly> semanas, IReadOnlyList<Producto> productos, IReadOnlyList<Cliente> clientes)
    {
        foreach (var semana in semanas)
        {
            var azar = new Random(semana.DayNumber + 1701);
            var festiva = CalendarioDemanda.Temporada(semana) is not null;
            var lineas = productos.Where(producto => producto.DisponibleDesde <= semana && azar.Next(100) < 68)
                .OrderBy(_ => azar.Next()).Take(3)
                .Select(producto =>
                {
                    var flores = producto.Categoria == "Flores de corte";
                    var extra = flores && festiva ? 4 : 0;
                    return new LineaPedido
                    {
                        ProductoId = producto.Id, Cantidad = azar.Next(1, flores ? 9 : 5) + extra, PrecioUnitario = producto.Precio
                    };
                }).ToList();
            if (lineas.Count == 0)
                continue;

            yield return new Pedido
            {
                ClaveConfirmacion = Guid.NewGuid(), ClienteId = clientes[azar.Next(clientes.Count)].Id,
                FechaPedido = semana.AddDays(azar.Next(6)), Canal = azar.Next(2) == 0 ? "Local" : "WhatsApp",
                Estado = EstadoPedido.Entregado, Total = lineas.Sum(linea => linea.Cantidad * linea.PrecioUnitario), Lineas = lineas
            };
        }
    }
}
