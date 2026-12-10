using PetaloVerde.Nucleo.Aplicacion.Puertos;
using PetaloVerde.Nucleo.Aplicacion.Resultados;
using PetaloVerde.Nucleo.Aplicacion.Solicitudes;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Nucleo.Aplicacion;

public sealed class ServicioRutas(IConsultasPiloto consultas, IRepositorioPedidos repositorio, TimeProvider reloj, DepositoReparto deposito)
{
    private const int MAXIMO_PARADAS = 100;

    public Task GuardarPlanificacion(int pedidoId, DatosPlanificacionEntrega datos, CancellationToken cancelacion)
    {
        var franja = FranjaReparto.Resolver(datos.Franja, datos.VentanaInicio, datos.VentanaFin);
        Reglas.ValidarPlanificacionEntrega(datos.Latitud, datos.Longitud, franja.Inicio, franja.Fin);

        return repositorio.EjecutarEnTransaccion(async () =>
        {
            var pedido = await repositorio.BuscarPedido(pedidoId, cancelacion)
                ?? throw new ExcepcionNegocio("El pedido no existe.", 404);
            if (!EsPlanificable(pedido))
                throw new ExcepcionNegocio("Solo podés editar la planificación de entregas pendientes.", 409);

            var entrega = pedido.Entrega!;
            if ((entrega.Franja == FranjaReparto.EXPRESS) != (franja.Codigo == FranjaReparto.EXPRESS))
                throw new ExcepcionNegocio("Conservá el tipo de entrega registrado en el pedido.");
            if (entrega.Franja != franja.Codigo)
                franja.ValidarAbierta(entrega.FechaProgramada, Reglas.Hoy(reloj), Reglas.HoraCostaRica(reloj));
            if (entrega.Franja != franja.Codigo)
            {
                // Se evalúa la entrega con la franja y el destino nuevos, sin tocar la registrada.
                var propuesta = new Entrega
                {
                    Direccion = entrega.Direccion, FechaProgramada = entrega.FechaProgramada, HoraProgramada = franja.Inicio,
                    Latitud = datos.Latitud, Longitud = datos.Longitud, VentanaInicio = franja.Inicio, VentanaFin = franja.Fin, Franja = franja.Codigo, Responsable = entrega.Responsable,
                };
                await CapacidadFranja.Validar(repositorio, reloj, deposito, propuesta, pedido.Cliente, pedido.Id, cancelacion);
            }
            // Cambió el destino o la franja: el sistema la vuelve a asignar.
            AsignacionRutas.Anotar(entrega, null, null, null);
            entrega.Latitud = datos.Latitud;
            entrega.Longitud = datos.Longitud;
            entrega.Franja = franja.Codigo;
            entrega.VentanaInicio = franja.Inicio;
            entrega.VentanaFin = franja.Fin;
            if (entrega.HoraProgramada < franja.Inicio || entrega.HoraProgramada >= franja.Fin)
                entrega.HoraProgramada = franja.Inicio;
            return true;
        }, cancelacion);
    }

    // Una franja figura llena cuando ni una parada en la bodega cabe: es el mejor caso posible para cualquier destino.
    public async Task<IReadOnlyList<(string Codigo, bool Llena)>> Disponibilidad(DateOnly fecha, CancellationToken cancelacion)
    {
        var hoy = Reglas.Hoy(reloj);
        if (fecha < hoy)
            throw new ExcepcionNegocio("Seleccioná hoy o una fecha futura.");
        var resultado = new List<(string, bool)>();
        var cliente = new Cliente { Id = 0, Nombre = "", Correo = "", Telefono = "", Direccion = "" };
        foreach (var franja in FranjaReparto.REGULARES)
        {
            var cerrada = fecha == hoy && Reglas.HoraCostaRica(reloj) >= franja.Fin;
            var prueba = new Entrega
            {
                Direccion = "", FechaProgramada = fecha, HoraProgramada = franja.Inicio, Latitud = deposito.Latitud, Longitud = deposito.Longitud,
                VentanaInicio = franja.Inicio, VentanaFin = franja.Fin, Franja = franja.Codigo, Responsable = Entrega.SIN_ASIGNAR,
            };
            resultado.Add((franja.Codigo, cerrada || !await CapacidadFranja.Cabe(repositorio, reloj, deposito, prueba, cliente, null, cancelacion)));
        }
        return resultado;
    }

    public async Task<PlanRutas> Proponer(SolicitudRutas solicitud, CancellationToken cancelacion)
    {
        var hoy = Reglas.Hoy(reloj);
        if (solicitud.Fecha < hoy)
            throw new ExcepcionNegocio("Seleccioná hoy o una fecha futura para la ruta.");
        if (!Reglas.UbicacionValida(deposito.Latitud, deposito.Longitud))
            throw new ExcepcionNegocio("La ubicación de la bodega de reparto requiere configuración. Consultá con administración.", 503);
        var franja = FranjaReparto.Buscar(solicitud.Franja);
        var salida = franja.Inicio;
        var regreso = franja.Fin;
        if (solicitud.Fecha == hoy)
        {
            var ahora = Reglas.HoraCostaRica(reloj);
            if (ahora >= regreso)
                throw new ExcepcionNegocio("Esta franja ya cerró. Seleccioná otra franja o fecha.");
            if (ahora > salida)
                salida = TimeOnly.FromTimeSpan(TimeSpan.FromMinutes(Math.Ceiling(ahora.ToTimeSpan().TotalMinutes)));
            if (salida >= regreso)
                throw new ExcepcionNegocio("Ya no queda tiempo disponible para salir en esta franja.");
        }
        if (solicitud.Vehiculos is not { Length: >= 1 and <= 2 })
            throw new ExcepcionNegocio("Indicá uno o dos vehículos.");

        var vehiculos = solicitud.Vehiculos.OfType<string>().Distinct().ToArray();
        if (vehiculos.Length != solicitud.Vehiculos.Length || vehiculos.Any(vehiculo => !FranjaReparto.VEHICULOS.Contains(vehiculo)))
            throw new ExcepcionNegocio("Seleccioná vehículos válidos y distintos.");

        var pedidos = (await consultas.PedidosEntregaPendiente(solicitud.Fecha, cancelacion))
            .Where(pedido => pedido.Entrega!.FranjaOperativa == franja.Codigo).ToArray();
        if (pedidos.Length > MAXIMO_PARADAS)
            throw new ExcepcionNegocio($"La propuesta admite hasta {MAXIMO_PARADAS} entregas pendientes por día.");

        var ocupados = solicitud.Fecha == hoy ? await repositorio.VehiculosOcupadosExpress(cancelacion) : [];
        var disponibles = vehiculos.Except(ocupados).ToArray();
        var plan = PlanificadorRutas.Calcular(solicitud.Fecha, deposito, salida, regreso, disponibles, pedidos);
        return plan with { VehiculosOcupados = vehiculos.Intersect(ocupados).ToArray() };
    }

    public Task<RutaRepartidor> RutaDelRepartidor(string vehiculo, string? codigoFranja, CancellationToken cancelacion)
    {
        var franja = FranjaReparto.Buscar(codigoFranja);
        var hoy = Reglas.Hoy(reloj);
        return repositorio.EjecutarEnTransaccion(async () =>
        {
            await AsignacionRutas.Asignar(repositorio, reloj, deposito, hoy, franja, cancelacion);
            var express = await AsignacionRutas.VehiculoParaExpress(repositorio, hoy, cancelacion);
            var pedidos = await repositorio.EntregasDeReparto(hoy, cancelacion);
            var propios = pedidos.Where(pedido => pedido.Entrega!.Franja != FranjaReparto.EXPRESS && pedido.Entrega.Vehiculo == vehiculo
                && pedido.Entrega.FechaProgramada == hoy).OrderBy(pedido => pedido.Entrega!.OrdenRuta).ThenBy(pedido => pedido.Id).ToArray();
            return new RutaRepartidor(vehiculo,
                [.. propios.Where(pedido => pedido.Entrega!.FranjaOperativa == franja.Codigo).Select(Parada)],
                [.. propios.Where(pedido => pedido.Entrega!.FranjaOperativa != franja.Codigo && pedido.Estado == EstadoPedido.EnCamino).Select(Parada)],
                [.. pedidos.Where(pedido => pedido.Entrega!.Franja == FranjaReparto.EXPRESS && (pedido.Entrega.Vehiculo == vehiculo
                        ? pedido.Estado == EstadoPedido.EnCamino || pedido.Entrega.RegresoBodega is null && pedido.Estado == EstadoPedido.Entregado
                        : express == vehiculo && pedido.Estado == EstadoPedido.ListoParaEntrega && pedido.Entrega.FechaProgramada == hoy))
                    .OrderBy(pedido => pedido.Id).Select(Parada)]);
        }, cancelacion);

        static ParadaReparto Parada(Pedido pedido) => new(pedido.Id, pedido.Cliente.Nombre, pedido.Entrega!.Direccion,
            pedido.Estado, pedido.Entrega.LlegadaEstimada);
    }

    private static bool EsPlanificable(Pedido pedido) =>
        pedido.Entrega?.Estado == EstadoPedido.Pendiente && pedido.Estado is EstadoPedido.Pendiente or EstadoPedido.EnPreparacion or EstadoPedido.ListoParaEntrega;
}
