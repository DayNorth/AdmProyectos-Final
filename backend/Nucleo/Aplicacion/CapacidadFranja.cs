using PetaloVerde.Nucleo.Aplicacion.Puertos;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Nucleo.Aplicacion;

internal static class CapacidadFranja
{
    // Cada parada toma 10 min más el traslado: se simula la franja con las entregas ya registradas.
    internal static async Task Validar(IRepositorioPedidos repositorio, TimeProvider reloj, DepositoReparto? deposito,
        Entrega entrega, Cliente cliente, int? pedidoExcluido, CancellationToken cancelacion)
    {
        if (!await Cabe(repositorio, reloj, deposito, entrega, cliente, pedidoExcluido, cancelacion))
            throw new ExcepcionNegocio($"La franja {FranjaReparto.Buscar(entrega.Franja).Nombre} ya no tiene capacidad: cada parada toma {Reglas.MINUTOS_SERVICIO_ENTREGA} minutos más el traslado y las entregas registradas llenan el horario. Elegí otra franja o fecha.", 409);
    }

    internal static async Task<bool> Cabe(IRepositorioPedidos repositorio, TimeProvider reloj, DepositoReparto? deposito,
        Entrega entrega, Cliente cliente, int? pedidoExcluido, CancellationToken cancelacion)
    {
        if (deposito is not { Latitud: not null, Longitud: not null } || entrega.Franja == FranjaReparto.EXPRESS
            || entrega.Latitud is null || entrega.Longitud is null || entrega.VentanaInicio is null || entrega.VentanaFin is null)
            return true;
        var hoy = Reglas.Hoy(reloj);
        var franja = FranjaReparto.Buscar(entrega.Franja);
        var salida = franja.Inicio;
        if (entrega.FechaProgramada == hoy)
        {
            var ahora = Reglas.HoraCostaRica(reloj).ToTimeSpan();
            if (ahora > salida.ToTimeSpan())
                salida = TimeOnly.FromTimeSpan(TimeSpan.FromMinutes(Math.Ceiling(ahora.TotalMinutes)));
        }
        var ocupados = entrega.FechaProgramada == hoy ? await repositorio.VehiculosOcupadosExpress(cancelacion) : [];
        var vehiculos = FranjaReparto.VEHICULOS.Except(ocupados).ToArray();
        // Con el Id máximo la entrega evaluada se ordena al final: si falta tiempo, queda fuera ella y no las ya registradas.
        var nuevo = new Pedido { Id = int.MaxValue, Canal = "Local", Cliente = cliente, ClienteId = cliente.Id, Entrega = entrega };
        var existentes = (await repositorio.EntregasPendientes(entrega.FechaProgramada, cancelacion))
            .Where(pedido => pedido.Id != pedidoExcluido && pedido.Entrega!.FranjaOperativa == franja.Codigo);
        var plan = PlanificadorRutas.Calcular(entrega.FechaProgramada, deposito, salida, franja.Fin, vehiculos, [.. existentes, nuevo]);
        return vehiculos.Length > 0 && !plan.SinRuta.Any(sin => sin.PedidoId == int.MaxValue);
    }
}
