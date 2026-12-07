using PetaloVerde.Nucleo.Aplicacion.Puertos;
using PetaloVerde.Nucleo.Aplicacion;
using PetaloVerde.Nucleo.Aplicacion.Solicitudes;

namespace PetaloVerde.Api.Http;

internal static class RutasEntregas
{
    internal static void Configurar(RouteGroupBuilder apiPersonal)
    {
        apiPersonal.MapGet("/deliveries", async (IConsultasPiloto consultas, CancellationToken cancelacion) =>
            (await consultas.Pedidos(null, null, null, cancelacion)).Where(pedido => pedido.Entrega is not null)
                .OrderBy(pedido => pedido.Entrega!.FechaProgramada).ThenBy(pedido => pedido.Entrega!.HoraProgramada).ToArray());

        apiPersonal.MapPut("/deliveries/{pedidoId:int}/planning", async (int pedidoId, DatosPlanificacionEntrega datos,
            ServicioRutas servicio, CancellationToken cancelacion) =>
        {
            await servicio.GuardarPlanificacion(pedidoId, datos, cancelacion);
            return Results.NoContent();
        });
        apiPersonal.MapPost("/deliveries/routes", (SolicitudRutas solicitud, ServicioRutas servicio, CancellationToken cancelacion) =>
            servicio.Proponer(solicitud, cancelacion));
    }
}
