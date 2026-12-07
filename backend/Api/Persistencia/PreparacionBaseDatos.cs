using Microsoft.EntityFrameworkCore;
using PetaloVerde.Nucleo.Aplicacion;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Persistencia;

internal static class PreparacionBaseDatos
{
    internal static async Task Migrar(ContextoPiloto baseDatos)
    {
        await using var transaccion = await baseDatos.Database.BeginTransactionAsync();
        await baseDatos.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({RepositorioPostgres.BLOQUEO_ESCRITURAS})");
        await baseDatos.Database.ExecuteSqlRawAsync("""CREATE TABLE IF NOT EXISTS "SchemaVersions" ("Name" text PRIMARY KEY)""");
        var aplicadas = await baseDatos.Database.SqlQueryRaw<string>("""SELECT "Name" AS "Value" FROM "SchemaVersions" """).ToListAsync();
        var directorio = Path.Combine(AppContext.BaseDirectory, "Migrations");
        foreach (var ruta in Directory.GetFiles(directorio, "*.sql").Order(StringComparer.Ordinal))
        {
            var nombre = Path.GetFileName(ruta);
            if (aplicadas.Contains(nombre))
                continue;
            await baseDatos.Database.ExecuteSqlRawAsync(await File.ReadAllTextAsync(ruta));
            await baseDatos.Database.ExecuteSqlInterpolatedAsync($"""INSERT INTO "SchemaVersions" ("Name") VALUES ({nombre})""");
        }
        await transaccion.CommitAsync();
    }

    internal static async Task CargarDemostracion(ContextoPiloto baseDatos, DateOnly hoy)
    {
        await using var transaccion = await baseDatos.Database.BeginTransactionAsync();
        await baseDatos.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({RepositorioPostgres.BLOQUEO_ESCRITURAS})");
        if (!await baseDatos.Productos.AnyAsync() && !await baseDatos.Clientes.AnyAsync())
            await CrearCatalogoDemostracion(baseDatos, hoy);
        else if (!await baseDatos.Cobertura.AnyAsync(semana =>
            semana.Origen == "Histórico ficticio" || semana.Origen == HistoricoDemostracion.ORIGEN))
            return;

        await HistoricoDemostracion.Completar(baseDatos, hoy);
        await EntregasDemostracion.Completar(baseDatos, hoy);
        await RutasDemostracion.Completar(baseDatos, hoy);
        await ReportesDemostracion.Completar(baseDatos, hoy);
        await InventarioDemostracion.Completar(baseDatos, hoy);
        await ProveedoresDemostracion.Completar(baseDatos);
        await baseDatos.SaveChangesAsync();
        await CostosDemostracion.Completar(baseDatos, hoy);
        await baseDatos.SaveChangesAsync();
        await transaccion.CommitAsync();
    }

    private static async Task CrearCatalogoDemostracion(ContextoPiloto baseDatos, DateOnly hoy)
    {
        var cliente = new Cliente { Nombre = "Mariana Solano", Correo = "mariana@example.test", Telefono = "8888-0101", Direccion = "Barrio Escalante, San José" };
        var clienteHistorico = new Cliente { Nombre = "Ana Campos", Correo = "ana@example.test", Telefono = "8888-0102", Direccion = "San Pedro, Montes de Oca" };
        var primeraSemana = CalendarioDemanda.InicioHistorico(Reglas.Lunes(hoy));
        var peonias = new Producto { Nombre = "Peonías", Categoria = "Flores de corte", Descripcion = "Peonías rosadas por tallo", Precio = 2000, StockMinimo = 10, DisponibleDesde = primeraSemana };
        var rosas = new Producto { Nombre = "Rosas blancas", Categoria = "Flores de corte", Descripcion = "Rosas blancas por tallo", Precio = 1500, StockMinimo = 8, DisponibleDesde = primeraSemana };
        var follaje = new Producto { Nombre = "Eucalipto", Categoria = "Follaje", Descripcion = "Ramas de eucalipto", Precio = 850, StockMinimo = 5, DisponibleDesde = primeraSemana };
        var proveedor = new Proveedor(0, "Vivero del Valle", "8888-0103", "vivero@example.test", "Cartago");
        baseDatos.AddRange(cliente, clienteHistorico, peonias, rosas, follaje, proveedor);
        await baseDatos.SaveChangesAsync();
        baseDatos.AddRange(new ProductoProveedor(0, peonias.Id, proveedor.Id), new ProductoProveedor(0, rosas.Id, proveedor.Id));
        baseDatos.AddRange(
            new Lote { ProductoId = peonias.Id, Cantidad = 5, FechaIngreso = hoy.AddDays(-4) },
            new Lote { ProductoId = peonias.Id, Cantidad = 6, FechaIngreso = hoy.AddDays(-1) },
            new Lote { ProductoId = rosas.Id, Cantidad = 18, FechaIngreso = hoy.AddDays(-1) },
            new Lote { ProductoId = follaje.Id, Cantidad = 14, FechaIngreso = hoy });
        await baseDatos.SaveChangesAsync();
    }
}
