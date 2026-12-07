using Microsoft.EntityFrameworkCore;

namespace PetaloVerde.Api.Persistencia;

internal static class ProveedoresDemostracion
{
    private static readonly (Proveedor Proveedor, string[] Productos)[] FICHAS =
    [
        (new(0, "Finca Flores del Irazú", "2530-0141", "flores.irazu@example.test", "Tierra Blanca, Cartago"),
            ["Peonías", "Rosas blancas", "Rosas rojas", "Hortensias azules", "Girasoles", "Tulipanes blancos"]),
        (new(0, "Vivero Sendero Verde", "2268-0142", "sendero.verde@example.test", "San Rafael, Heredia"),
            ["Orquídea en maceta", "Eucalipto", "Gypsophila blanca", "Ruscus verde"]),
        (new(0, "Empaques Valle Central", "2280-0143", "empaques.valle@example.test", "Curridabat, San José"),
            ["Jarrón de vidrio", "Cinta de yute", "Tarjeta ilustrada"]),
        (new(0, "Taller Cacao Montano", "2228-0144", "cacao.montano@example.test", "Escazú, San José"),
            ["Caja de chocolates"])
    ];

    internal static async Task Completar(ContextoPiloto baseDatos)
    {
        var nombres = FICHAS.SelectMany(ficha => ficha.Productos).ToArray();
        var productos = await baseDatos.Productos.Where(producto => nombres.Contains(producto.Nombre))
            .OrderBy(producto => producto.Id).Select(producto => new { producto.Id, producto.Nombre }).ToListAsync();
        var productosPorNombre = productos.DistinctBy(producto => producto.Nombre)
            .ToDictionary(producto => producto.Nombre, producto => producto.Id);

        var correos = FICHAS.Select(ficha => ficha.Proveedor.Correo).ToArray();
        var registrados = await baseDatos.Set<Proveedor>().Where(proveedor => correos.Contains(proveedor.Correo))
            .OrderBy(proveedor => proveedor.Id).ToListAsync();
        var proveedores = registrados.DistinctBy(proveedor => proveedor.Correo).ToDictionary(proveedor => proveedor.Correo);
        var nuevos = FICHAS.Where(ficha => ficha.Productos.Any(productosPorNombre.ContainsKey)
            && !proveedores.ContainsKey(ficha.Proveedor.Correo)).Select(ficha => ficha.Proveedor with { }).ToArray();
        baseDatos.AddRange(nuevos);
        await baseDatos.SaveChangesAsync();
        foreach (var proveedor in nuevos)
            proveedores.Add(proveedor.Correo, proveedor);

        var ids = proveedores.Values.Select(proveedor => proveedor.Id).ToArray();
        var registradosVinculos = await baseDatos.Set<ProductoProveedor>()
            .Where(vinculo => ids.Contains(vinculo.ProveedorId)).ToListAsync();
        var vinculos = registradosVinculos.Select(vinculo => (vinculo.ProductoId, vinculo.ProveedorId)).ToHashSet();
        foreach (var ficha in FICHAS)
        {
            if (!proveedores.TryGetValue(ficha.Proveedor.Correo, out var proveedor))
                continue;

            foreach (var nombre in ficha.Productos)
            {
                if (productosPorNombre.TryGetValue(nombre, out var productoId) && vinculos.Add((productoId, proveedor.Id)))
                    baseDatos.Add(new ProductoProveedor(0, productoId, proveedor.Id));
            }
        }
    }
}
