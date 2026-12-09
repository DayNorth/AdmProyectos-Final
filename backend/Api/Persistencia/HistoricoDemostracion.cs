using Microsoft.EntityFrameworkCore;
using PetaloVerde.Nucleo.Aplicacion;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Persistencia;

internal static class HistoricoDemostracion
{
    internal const string ORIGEN = "Histórico estacional simulado";
    private const string CORREO_DEMO = "ana@example.test";
    private static readonly string[] CANALES = ["Local", "WhatsApp", "Redes sociales", "Tienda en línea"];
    private static readonly (string Nombre, string Correo, string Telefono, string Direccion)[] CLIENTES =
    [
        ("Laura Rojas", "laura.rojas@example.test", "8888-0111", "San Rafael, Escazú"),
        ("Andrés Jiménez", "andres.jimenez@example.test", "8888-0112", "Mercedes, Heredia"),
        ("Lucía Mora", "lucia.mora@example.test", "8888-0113", "Curridabat, San José"),
        ("Diego Vargas", "diego.vargas@example.test", "8888-0114", "Pozos, Santa Ana"),
        ("Sofía Salas", "sofia.salas@example.test", "8888-0115", "San Francisco, Heredia")
    ];

    internal static async Task Completar(ContextoPiloto baseDatos, DateOnly hoy)
    {
        if (await baseDatos.Cobertura.AnyAsync(semana => semana.Origen == ORIGEN))
            return;

        var cliente = await baseDatos.Clientes.FirstOrDefaultAsync(registro => registro.Correo == CORREO_DEMO);
        var productos = await baseDatos.Productos
            .Where(producto => producto.Nombre == "Peonías" || producto.Nombre == "Rosas blancas" || producto.Nombre == "Eucalipto")
            .OrderBy(producto => producto.Id).ToListAsync();
        if (cliente is null || productos.Count != 3 || productos.Select(producto => producto.Nombre).Distinct().Count() != 3)
            return;

        var corte = Reglas.Lunes(hoy);
        var inicio = CalendarioDemanda.InicioHistorico(corte);
        var cubiertas = (await baseDatos.Cobertura.Where(registro => registro.Semana >= inicio && registro.Semana < corte)
            .Select(registro => registro.Semana).ToListAsync()).ToHashSet();
        var fechasConPedidos = await baseDatos.Pedidos.Where(pedido => pedido.FechaPedido >= inicio && pedido.FechaPedido < corte)
            .Select(pedido => pedido.FechaPedido).Distinct().ToListAsync();
        cubiertas.UnionWith(fechasConPedidos.Select(Reglas.Lunes));

        if (cubiertas.Count >= (corte.DayNumber - inicio.DayNumber) / 7)
            return;

        var clientes = await CargarClientes(baseDatos, cliente);
        DateOnly? primeraSemanaGenerada = null;
        for (var semana = inicio; semana < corte; semana = semana.AddDays(7))
        {
            if (cubiertas.Contains(semana))
                continue;

            primeraSemanaGenerada ??= semana;
            baseDatos.Cobertura.Add(new SemanaObservada
            {
                Semana = semana, Origen = ORIGEN, Evento = CalendarioDemanda.Temporada(semana)
            });
            baseDatos.Pedidos.AddRange(CrearPedidos(semana, clientes, productos));
        }

        if (primeraSemanaGenerada is DateOnly primera)
        {
            foreach (var producto in productos.Where(producto => producto.DisponibleDesde > primera))
                baseDatos.Entry(producto).Property(registro => registro.DisponibleDesde).CurrentValue = primera;
        }
    }

    private static async Task<IReadOnlyList<Cliente>> CargarClientes(ContextoPiloto baseDatos, Cliente clienteHistorico)
    {
        var correos = CLIENTES.Select(ficha => ficha.Correo).ToArray();
        var registrados = await baseDatos.Clientes.Where(cliente => correos.Contains(cliente.Correo))
            .Select(cliente => cliente.Correo).ToListAsync();
        var nuevos = CLIENTES.Where(ficha => !registrados.Contains(ficha.Correo)).Select(ficha => new Cliente
        {
            Nombre = ficha.Nombre, Correo = ficha.Correo, Telefono = ficha.Telefono, Direccion = ficha.Direccion
        }).ToArray();
        baseDatos.Clientes.AddRange(nuevos);
        await baseDatos.SaveChangesAsync();
        return [clienteHistorico, .. nuevos];
    }

    internal static IEnumerable<Pedido> CrearPedidos(DateOnly semana, IReadOnlyList<Cliente> clientes, IReadOnlyList<Producto> productos)
    {
        var azar = new Random(semana.DayNumber);
        var temporada = CalendarioDemanda.Temporada(semana);
        // Estacionalidad mensual simulada: abril a junio vende más y enero y septiembre menos.
        var ajusteMes = semana.AddDays(3).Month switch { >= 4 and <= 6 => 3, 1 or 9 => -1, _ => 0 };
        var cantidadPedidos = azar.Next(4, 8) + ajusteMes + (temporada is null ? 0 : 4);
        for (var indice = 0; indice < cantidadPedidos; indice++)
        {
            var lineas = new List<LineaPedido>();
            foreach (var producto in productos)
            {
                var (minimo, maximo, probabilidad) = producto.Nombre switch
                {
                    "Rosas blancas" => (3, 9, 85),
                    "Eucalipto" => (1, 5, 60),
                    _ => (1, 5, 55)
                };

                if (azar.Next(100) >= probabilidad)
                    continue;

                var extra = temporada switch
                {
                    CalendarioDemanda.FIN_DE_ANO => producto.Nombre == "Rosas blancas" ? 3 : 1,
                    CalendarioDemanda.NAVIDAD => producto.Nombre == "Eucalipto" ? 3 : 1,
                    CalendarioDemanda.SAN_VALENTIN => producto.Nombre == "Rosas blancas" ? 3 : 0,
                    CalendarioDemanda.DIA_DE_LA_MADRE => 2,
                    CalendarioDemanda.DIA_DEL_PADRE => producto.Nombre == "Eucalipto" ? 2 : 0,
                    _ => 0
                };
                lineas.Add(new LineaPedido
                {
                    ProductoId = producto.Id, Cantidad = azar.Next(minimo, maximo) + extra, PrecioUnitario = producto.Precio
                });
            }

            if (lineas.Count == 0)
            {
                var producto = productos[azar.Next(productos.Count)];
                lineas.Add(new LineaPedido { ProductoId = producto.Id, Cantidad = azar.Next(1, 4), PrecioUnitario = producto.Precio });
            }

            yield return new Pedido
            {
                ClaveConfirmacion = Guid.NewGuid(), ClienteId = clientes[azar.Next(clientes.Count)].Id, FechaPedido = semana.AddDays(azar.Next(6)),
                Canal = CANALES[azar.Next(CANALES.Length)], Estado = EstadoPedido.Entregado,
                Total = lineas.Sum(linea => linea.Cantidad * linea.PrecioUnitario), Lineas = lineas
            };
        }
    }
}
