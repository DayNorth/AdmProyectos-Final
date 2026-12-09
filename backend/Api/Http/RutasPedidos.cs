using PetaloVerde.Nucleo.Aplicacion;
using PetaloVerde.Nucleo.Aplicacion.Puertos;
using PetaloVerde.Nucleo.Aplicacion.Solicitudes;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Http;

internal static class RutasPedidos
{
    internal static void Configurar(RouteGroupBuilder apiPersonal)
    {
        apiPersonal.MapGet("/orders", (IConsultasPiloto consultas, CancellationToken cancelacion) => consultas.Pedidos(null, null, null, cancelacion));
        apiPersonal.MapGet("/orders/{id:int}", async (int id, IConsultasPiloto consultas, CancellationToken cancelacion) =>
            await consultas.Pedido(id, cancelacion) ?? throw new ExcepcionNegocio("El pedido no existe.", 404));
        apiPersonal.MapPost("/orders", (SolicitudPedido datos, ServicioPedidos pedidos, CancellationToken cancelacion) => pedidos.Confirmar(datos, cancelacion));
        apiPersonal.MapPost("/orders/{id:int}/status", (int id, DatosEstado datos, ServicioPedidos pedidos, CancellationToken cancelacion) =>
            pedidos.CambiarEstado(id, datos.Accion ?? throw new ExcepcionNegocio("Seleccioná una acción."), cancelacion, datos.Responsable, datos.Vehiculo));
    }
}
