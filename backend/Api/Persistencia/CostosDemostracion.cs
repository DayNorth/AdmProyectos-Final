using Microsoft.EntityFrameworkCore;
using PetaloVerde.Nucleo.Aplicacion;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Persistencia;

internal static class CostosDemostracion
{
    private static readonly IReadOnlyDictionary<string, decimal> COSTOS_BASE = new Dictionary<string, decimal>
    {
        ["Peonías"] = 1120m,
        ["Rosas blancas"] = 760m,
        ["Eucalipto"] = 390m,
        ["Ramo mixto de temporada"] = 9450m,
        ["Arreglo de mesa en base cerámica"] = 15750m,
        ["Orquídea en maceta"] = 9950m,
        ["Tarjeta ilustrada"] = 460m,
        ["Caja de chocolates"] = 3850m,
        ["Rosas rojas"] = 950m,
        ["Hortensias azules"] = 1190m,
        ["Girasoles"] = 620m,
        ["Tulipanes blancos"] = 1510m,
        ["Gypsophila blanca"] = 530m,
        ["Ruscus verde"] = 290m,
        ["Jarrón de vidrio"] = 2510m,
        ["Cinta de yute"] = 960m
    };

    internal static async Task Completar(ContextoPiloto baseDatos, DateOnly hoy)
    {
        var nombres = COSTOS_BASE.Keys.ToArray();
        var productos = await baseDatos.Productos
            .Where(producto => nombres.Contains(producto.Nombre)).OrderBy(producto => producto.Id).ToListAsync();
        foreach (var producto in productos.DistinctBy(producto => producto.Nombre).Where(producto => producto.CostoUnitario is null))
        {
            producto.CostoUnitario = Calcular(producto.Nombre, producto.Categoria, hoy);
            producto.CostoSimulado = true;
        }

        var claves = EntregasDemostracion.ClavesPedidos().Concat(RutasDemostracion.ClavesPedidos())
            .Append(InventarioDemostracion.CLAVE_RETIRO).ToArray();
        // Las ventas operativas asignan lotes. Los ejemplos que también asignan lotes tienen claves fijas.
        var lineas = await baseDatos.Pedidos
            .Where(pedido => claves.Contains(pedido.ClaveConfirmacion)
                || (pedido.Estado == EstadoPedido.Entregado && pedido.Cliente.Correo.EndsWith("@example.test")))
            .SelectMany(pedido => pedido.Lineas
                .Where(linea => linea.CostoUnitario == null && nombres.Contains(linea.Producto.Nombre)
                    && (!linea.Asignaciones.Any() || claves.Contains(pedido.ClaveConfirmacion)))
                .Select(linea => new { Linea = linea, pedido.FechaPedido, linea.Producto.Nombre, linea.Producto.Categoria }))
            .ToListAsync();
        foreach (var registro in lineas)
        {
            registro.Linea.CostoUnitario = Calcular(registro.Nombre, registro.Categoria, registro.FechaPedido);
            registro.Linea.CostoSimulado = true;
        }
    }

    internal static decimal Calcular(string nombre, string categoria, DateOnly fecha)
    {
        var factor = categoria is "Flores de corte" or "Follaje" or "Ramos" or "Arreglos"
            ? CalendarioDemanda.Temporada(Reglas.Lunes(fecha)) switch
            {
                CalendarioDemanda.NAVIDAD => 1.12m,
                CalendarioDemanda.FIN_DE_ANO => 1.08m,
                _ => 1m
            }
            : 1m;
        return decimal.Round(COSTOS_BASE[nombre] * factor, 2);
    }
}
