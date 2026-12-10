using PetaloVerde.Nucleo.Aplicacion.Puertos;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Nucleo.Aplicacion;

// El sistema decide qué vehículo lleva cada entrega. Se llama dentro de una transacción.
internal static class AsignacionRutas
{
    internal static async Task Asignar(IRepositorioPedidos repositorio, TimeProvider reloj, DepositoReparto? deposito,
        DateOnly fecha, FranjaReparto franja, CancellationToken cancelacion)
    {
        var pedidos = (await repositorio.EntregasDeReparto(fecha, cancelacion))
            .Where(pedido => pedido.Entrega!.FechaProgramada == fecha && pedido.Entrega.Franja != FranjaReparto.EXPRESS
                && pedido.Entrega.FranjaOperativa == franja.Codigo)
            .OrderBy(pedido => pedido.Id).ToArray();
        var ocupados = fecha == Reglas.Hoy(reloj) ? await repositorio.VehiculosOcupadosExpress(cancelacion) : [];
        var vehiculos = FranjaReparto.VEHICULOS.Except(ocupados).ToArray();
        if (vehiculos.Length == 0)
            vehiculos = [.. FranjaReparto.VEHICULOS];

        // Mientras nadie haya salido se optimiza de nuevo; después, el orden asignado ya no cambia.
        var enMarcha = pedidos.Any(pedido => pedido.Entrega is { Estado: not EstadoPedido.Pendiente, Vehiculo: not null });
        if (!enMarcha && deposito is { Latitud: not null, Longitud: not null })
        {
            var pendientes = pedidos.Where(pedido => pedido.Entrega!.Estado == EstadoPedido.Pendiente).ToArray();
            foreach (var pedido in pendientes)
                Anotar(pedido.Entrega!, null, null, null);
            // La salida es la apertura de la franja para que el resultado no cambie según la hora de consulta.
            var plan = PlanificadorRutas.Calcular(fecha, deposito, franja.Inicio, franja.Fin, vehiculos, pendientes);
            foreach (var ruta in plan.Rutas)
                for (var puesto = 0; puesto < ruta.Paradas.Count; puesto++)
                    Anotar(pendientes.Single(pedido => pedido.Id == ruta.Paradas[puesto].PedidoId).Entrega!,
                        ruta.Vehiculo, puesto + 1, ruta.Paradas[puesto].InicioEntrega);
        }

        // Lo que no cabe, o llegó con la ruta en marcha, va al final de quien tenga menos paradas.
        foreach (var pedido in pedidos.Where(pedido => pedido.Entrega is { Vehiculo: null, Estado: not EstadoPedido.Entregado }))
        {
            var vehiculo = vehiculos.MinBy(candidato => pedidos.Count(otro => otro.Entrega!.Vehiculo == candidato))!;
            var ultimo = pedidos.Where(otro => otro.Entrega!.Vehiculo == vehiculo).Max(otro => otro.Entrega!.OrdenRuta) ?? 0;
            Anotar(pedido.Entrega!, vehiculo, ultimo + 1, null);
        }
    }

    // Express sale de inmediato: se prefiere la motocicleta y un vehículo que no esté en la calle.
    internal static async Task<string?> VehiculoParaExpress(IRepositorioPedidos repositorio, DateOnly hoy, CancellationToken cancelacion)
    {
        var ocupados = await repositorio.VehiculosOcupadosExpress(cancelacion);
        var enRuta = (await repositorio.EntregasDeReparto(hoy, cancelacion))
            .Where(pedido => pedido.Entrega!.Estado == EstadoPedido.EnCamino).Select(pedido => pedido.Entrega!.Vehiculo).ToHashSet();
        var libres = FranjaReparto.VEHICULOS.Reverse().Except(ocupados).ToArray();
        return libres.FirstOrDefault(vehiculo => !enRuta.Contains(vehiculo)) ?? libres.FirstOrDefault();
    }

    internal static void Anotar(Entrega entrega, string? vehiculo, int? orden, TimeOnly? llegada)
    {
        entrega.Vehiculo = vehiculo;
        entrega.OrdenRuta = orden;
        entrega.LlegadaEstimada = llegada;
        entrega.Responsable = vehiculo is null ? Entrega.SIN_ASIGNAR : "Repartidor " + vehiculo;
    }
}
