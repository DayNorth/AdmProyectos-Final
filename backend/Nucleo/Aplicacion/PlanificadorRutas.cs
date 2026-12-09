using PetaloVerde.Nucleo.Aplicacion.Resultados;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Nucleo.Aplicacion;

internal static class PlanificadorRutas
{
    private const double RADIO_TIERRA_KM = 6371;
    private const double FACTOR_DESVIO = 1.25;
    private const double VELOCIDAD_KM_H = 30;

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
        var refinada = Refinar(pedidos.Where(pedido => optimizada.Rutas.Any(ruta => ruta.Paradas.Any(parada => parada.PedidoId == pedido.Id))).ToArray(),
            punto, salida, regresoLimite, vehiculos);
        if (refinada is not null && (refinada.Sum(ruta => ruta.MinutosViaje), refinada.Sum(ruta => ruta.Kilometros))
            .CompareTo((optimizada.Rutas.Sum(ruta => ruta.MinutosViaje), optimizada.Rutas.Sum(ruta => ruta.Kilometros))) < 0)
            optimizada = (refinada, optimizada.SinRuta);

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
                var disponibles = Math.Max(0, (int)(regresoLimite.ToTimeSpan() - salida.ToTimeSpan()).TotalMinutes);
                sinRuta.Add(new EntregaSinRuta(pedido.Id, pedido.Cliente.Nombre,
                    $"No alcanza el tiempo: entre la salida ({salida:HH\\:mm}) y el regreso límite ({regresoLimite:HH\\:mm}) quedan {disponibles} min, " +
                    "y no cabe esta parada con el trayecto, los 10 min de entrega y el regreso a la bodega."));
                continue;
            }

            paradasPorRuta[mejorVehiculo].Insert(mejorPosicion, pedido);
            propuestas[mejorVehiculo] = mejorRuta;
        }

        return (propuestas.OfType<RutaPropuesta>().ToArray(), sinRuta);
    }

    // La inserción golosa puede quedar en un reparto peor; con pocas paradas se prueban todos los repartos y órdenes.
    // shortcut: búsqueda exhaustiva solo hasta MAXIMO_PARADAS_EXHAUSTIVO, usar búsqueda local o un solver con más paradas.
    private const int MAXIMO_PARADAS_EXHAUSTIVO = 7;

    private static RutaPropuesta[]? Refinar(IReadOnlyList<Pedido> servidos, (double Latitud, double Longitud) deposito,
        TimeOnly salida, TimeOnly regresoLimite, IReadOnlyList<string> vehiculos)
    {
        if (servidos.Count < 2 || servidos.Count > MAXIMO_PARADAS_EXHAUSTIVO)
            return null;
        var listas = vehiculos.Select(_ => new List<Pedido>()).ToArray();
        var actuales = new RutaPropuesta?[vehiculos.Count];
        RutaPropuesta[]? mejor = null;
        var mejorValor = (Minutos: int.MaxValue, Kilometros: double.PositiveInfinity);

        void Buscar(int indice)
        {
            if (indice == servidos.Count)
            {
                var rutas = actuales.OfType<RutaPropuesta>().ToArray();
                var valor = (Minutos: rutas.Sum(ruta => ruta.MinutosViaje), Kilometros: rutas.Sum(ruta => ruta.Kilometros));
                if (valor.CompareTo(mejorValor) < 0)
                    (mejor, mejorValor) = (rutas, valor);
                return;
            }
            for (var vehiculo = 0; vehiculo < vehiculos.Count; vehiculo++)
                for (var posicion = 0; posicion <= listas[vehiculo].Count; posicion++)
                {
                    listas[vehiculo].Insert(posicion, servidos[indice]);
                    // Agregar paradas nunca adelanta a las demás: una ruta inviable no se vuelve viable.
                    var candidata = Simular(vehiculos[vehiculo], listas[vehiculo], deposito, salida, regresoLimite);
                    if (candidata is not null)
                    {
                        var previa = actuales[vehiculo];
                        actuales[vehiculo] = candidata;
                        Buscar(indice + 1);
                        actuales[vehiculo] = previa;
                    }
                    listas[vehiculo].RemoveAt(posicion);
                }
        }

        Buscar(0);
        return mejor;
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

            var finServicio = hora + TimeSpan.FromMinutes(Reglas.MINUTOS_SERVICIO_ENTREGA);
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
