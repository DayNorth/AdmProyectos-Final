using PetaloVerde.Nucleo.Aplicacion.Resultados;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Nucleo.Aplicacion;

internal static class PlanificadorRutas
{
    private const double RADIO_TIERRA_KM = 6371;
    private const double FACTOR_DESVIO = 1.25;
    private const double VELOCIDAD_KM_H = 30;
    private const int MINUTOS_ENTREGA = 10;

    internal static PlanRutas Calcular(DateOnly fecha, DepositoReparto deposito,
        TimeOnly salida, TimeOnly regresoLimite, IReadOnlyList<string> vehiculos, IReadOnlyList<Pedido> pedidos)
    {
        var punto = (Latitud: deposito.Latitud!.Value, Longitud: deposito.Longitud!.Value);
        var agendas = pedidos.OrderBy(pedido => pedido.Entrega!.HoraProgramada).ThenBy(pedido => pedido.Id);
        var normal = Construir(agendas, punto, salida, regresoLimite, vehiculos, reordenar: false);
        var optimizada = Construir(agendas.OrderBy(pedido => pedido.Entrega!.VentanaFin)
            .ThenBy(pedido => pedido.Entrega!.HoraProgramada).ThenBy(pedido => pedido.Id),
            punto, salida, regresoLimite, vehiculos, reordenar: true);
        var pedidosNormales = normal.Rutas.SelectMany(ruta => ruta.Paradas).Select(parada => parada.PedidoId).ToHashSet();
        var pedidosOptimizados = optimizada.Rutas.SelectMany(ruta => ruta.Paradas).Select(parada => parada.PedidoId).ToHashSet();
        if (!pedidosNormales.IsSubsetOf(pedidosOptimizados)
            || (pedidosNormales.Count == pedidosOptimizados.Count
                && optimizada.Rutas.Sum(ruta => ruta.MinutosViaje) > normal.Rutas.Sum(ruta => ruta.MinutosViaje)))
            optimizada = normal;

        return new PlanRutas(fecha, deposito.Nombre, punto.Latitud, punto.Longitud,
            optimizada.Rutas, optimizada.SinRuta, normal.Rutas, normal.SinRuta);
    }

    private static (RutaPropuesta[] Rutas, List<EntregaSinRuta> SinRuta) Construir(IEnumerable<Pedido> pedidos,
        (double Latitud, double Longitud) deposito, TimeOnly salida, TimeOnly regresoLimite, IReadOnlyList<string> vehiculos, bool reordenar)
    {
        var paradasPorRuta = vehiculos.Select(_ => new List<Pedido>()).ToArray();
        var propuestas = new RutaPropuesta?[vehiculos.Count];
        var sinRuta = new List<EntregaSinRuta>();

        foreach (var pedido in pedidos)
        {
            var entrega = pedido.Entrega!;
            if (entrega.Latitud is null || entrega.Longitud is null || entrega.VentanaInicio is null || entrega.VentanaFin is null)
            {
                sinRuta.Add(new EntregaSinRuta(pedido.Id, pedido.Cliente.Nombre, "Falta la ubicación o la franja horaria."));
                continue;
            }

            var mejorVehiculo = -1;
            var mejorPosicion = 0;
            var menosMinutos = int.MaxValue;
            var menosKilometros = double.PositiveInfinity;
            RutaPropuesta? mejorRuta = null;
            for (var vehiculo = 0; vehiculo < vehiculos.Count; vehiculo++)
            {
                var paradas = paradasPorRuta[vehiculo];
                for (var posicion = reordenar ? 0 : paradas.Count; posicion <= paradas.Count; posicion++)
                {
                    paradas.Insert(posicion, pedido);
                    var candidata = Simular(vehiculos[vehiculo], paradas, deposito, salida, regresoLimite);
                    paradas.RemoveAt(posicion);
                    if (candidata is null)
                        continue;

                    var minutos = candidata.MinutosViaje - (propuestas[vehiculo]?.MinutosViaje ?? 0);
                    var kilometros = candidata.Kilometros - (propuestas[vehiculo]?.Kilometros ?? 0);
                    if (minutos < menosMinutos || (minutos == menosMinutos && kilometros < menosKilometros))
                    {
                        mejorVehiculo = vehiculo;
                        mejorPosicion = posicion;
                        menosMinutos = minutos;
                        menosKilometros = kilometros;
                        mejorRuta = candidata;
                    }
                }
            }

            if (mejorRuta is null)
            {
                sinRuta.Add(new EntregaSinRuta(pedido.Id, pedido.Cliente.Nombre, "No encaja en las franjas y el horario de regreso de la propuesta."));
                continue;
            }

            paradasPorRuta[mejorVehiculo].Insert(mejorPosicion, pedido);
            propuestas[mejorVehiculo] = mejorRuta;
        }

        return (propuestas.OfType<RutaPropuesta>().ToArray(), sinRuta);
    }

    private static RutaPropuesta? Simular(string vehiculo, IReadOnlyList<Pedido> pedidos, (double Latitud, double Longitud) deposito,
        TimeOnly salida, TimeOnly regresoLimite)
    {
        var posicion = deposito;
        var hora = salida.ToTimeSpan();
        var kilometros = 0d;
        var minutosViaje = 0;
        var paradas = new List<ParadaRuta>(pedidos.Count);
        foreach (var pedido in pedidos)
        {
            var entrega = pedido.Entrega!;
            var destino = (Latitud: entrega.Latitud!.Value, Longitud: entrega.Longitud!.Value);
            var tramo = Distancia(posicion, destino);
            kilometros += tramo;
            var minutosTramo = MinutosTrayecto(tramo);
            minutosViaje += minutosTramo;
            hora += TimeSpan.FromMinutes(minutosTramo);
            var inicioVentana = entrega.VentanaInicio!.Value.ToTimeSpan();
            if (hora < inicioVentana)
                hora = inicioVentana;

            var finServicio = hora + TimeSpan.FromMinutes(MINUTOS_ENTREGA);
            if (finServicio > entrega.VentanaFin!.Value.ToTimeSpan())
                return null;

            paradas.Add(new ParadaRuta(pedido.Id, pedido.Cliente.Nombre, entrega.Direccion, TimeOnly.FromTimeSpan(hora),
                entrega.VentanaInicio.Value, entrega.VentanaFin.Value, destino.Latitud, destino.Longitud));
            hora = finServicio;
            posicion = destino;
        }

        var distanciaRegreso = Distancia(posicion, deposito);
        var minutosRegreso = MinutosTrayecto(distanciaRegreso);
        hora += TimeSpan.FromMinutes(minutosRegreso);
        return hora <= regresoLimite.ToTimeSpan()
            ? new RutaPropuesta(vehiculo, salida, TimeOnly.FromTimeSpan(hora), kilometros + distanciaRegreso,
                minutosViaje + minutosRegreso, paradas)
            : null;
    }

    private static int MinutosTrayecto(double kilometros) => (int)Math.Ceiling(kilometros * 60 / VELOCIDAD_KM_H);

    private static double Distancia((double Latitud, double Longitud) desde, (double Latitud, double Longitud) hasta)
    {
        // shortcut: se estima el trayecto con distancia geográfica; usar una matriz vial cuando se disponga de tiempos por carretera.
        var factorRadianes = Math.PI / 180;
        var latitudInicial = desde.Latitud * factorRadianes;
        var latitudFinal = hasta.Latitud * factorRadianes;
        var diferenciaLongitud = (hasta.Longitud - desde.Longitud) * factorRadianes;
        var angulo = Math.Pow(Math.Sin((latitudFinal - latitudInicial) / 2), 2)
            + Math.Cos(latitudInicial) * Math.Cos(latitudFinal) * Math.Pow(Math.Sin(diferenciaLongitud / 2), 2);
        return 2 * RADIO_TIERRA_KM * Math.Asin(Math.Sqrt(Math.Clamp(angulo, 0, 1))) * FACTOR_DESVIO;
    }
}
