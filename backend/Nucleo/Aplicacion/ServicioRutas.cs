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
        if (!UbicacionValida(datos.Latitud, datos.Longitud))
            throw new ExcepcionNegocio("Revisá la latitud y longitud de la entrega.");
        if (datos.VentanaInicio is null || datos.VentanaFin is null || datos.VentanaFin <= datos.VentanaInicio)
            throw new ExcepcionNegocio("La franja de entrega requiere una hora final posterior a la inicial.");

        return repositorio.EjecutarEnTransaccion(async () =>
        {
            var pedido = await repositorio.BuscarPedido(pedidoId, cancelacion)
                ?? throw new ExcepcionNegocio("El pedido no existe.", 404);
            if (!EsPlanificable(pedido))
                throw new ExcepcionNegocio("Solo podés editar la planificación de entregas pendientes.", 409);

            var entrega = pedido.Entrega!;
            entrega.Latitud = datos.Latitud;
            entrega.Longitud = datos.Longitud;
            entrega.VentanaInicio = datos.VentanaInicio;
            entrega.VentanaFin = datos.VentanaFin;
            return true;
        }, cancelacion);
    }

    public async Task<PlanRutas> Proponer(SolicitudRutas solicitud, CancellationToken cancelacion)
    {
        if (solicitud.Fecha < Reglas.Hoy(reloj))
            throw new ExcepcionNegocio("Seleccioná hoy o una fecha futura para la ruta.");
        if (!UbicacionValida(deposito.Latitud, deposito.Longitud))
            throw new ExcepcionNegocio("La ubicación de la bodega de reparto requiere configuración. Consultá con administración.", 503);
        if (solicitud.Salida is not TimeOnly salida || solicitud.RegresoLimite is not TimeOnly regreso || regreso <= salida)
            throw new ExcepcionNegocio("Indicá una hora de regreso límite posterior a la salida.");
        if (solicitud.Vehiculos is not { Length: >= 1 and <= 2 })
            throw new ExcepcionNegocio("Indicá uno o dos vehículos.");

        var vehiculos = solicitud.Vehiculos.Select(nombre => Reglas.Obligatorio(nombre, 60, "Vehículo")).ToArray();
        if (vehiculos.Distinct(StringComparer.OrdinalIgnoreCase).Count() != vehiculos.Length)
            throw new ExcepcionNegocio("Usá nombres distintos para los vehículos.");

        var pedidos = await consultas.PedidosEntregaPendiente(solicitud.Fecha, cancelacion);
        if (pedidos.Count > MAXIMO_PARADAS)
            throw new ExcepcionNegocio($"La propuesta admite hasta {MAXIMO_PARADAS} entregas pendientes por día.");

        return PlanificadorRutas.Calcular(solicitud.Fecha, deposito, salida, regreso, vehiculos, pedidos);
    }

    private static bool EsPlanificable(Pedido pedido) =>
        pedido.Entrega?.Estado == EstadoPedido.Pendiente && pedido.Estado is EstadoPedido.Pendiente or EstadoPedido.EnPreparacion;

    private static bool UbicacionValida(double? latitud, double? longitud) =>
        latitud is double norte && double.IsFinite(norte) && norte is >= -90 and <= 90
        && longitud is double este && double.IsFinite(este) && este is >= -180 and <= 180;
}
