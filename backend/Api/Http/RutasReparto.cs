using System.Security.Claims;
using PetaloVerde.Api.Seguridad;
using PetaloVerde.Nucleo.Aplicacion;
using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Http;

// Lo que el repartidor necesita del día, sin importes ni datos de contacto. Cada cuenta ve solo su vehículo.
internal static class RutasReparto
{
    internal static void Configurar(RouteGroupBuilder apiSesion, RouteGroupBuilder apiRepartidor)
    {
        apiSesion.MapGet("/entregas/jornada", () => new { Franjas = FranjaReparto.REGULARES, Vehiculos = FranjaReparto.VEHICULOS });

        apiRepartidor.MapGet("/reparto/ruta", (string franja, ClaimsPrincipal usuario, ServicioRutas servicio, CancellationToken cancelacion) =>
            servicio.RutaDelRepartidor(usuario.FindFirstValue(CuentaPersonal.VEHICULO)!, franja, cancelacion));

        apiRepartidor.MapPost("/reparto/entregas/{pedidoId:int}/estado", async (int pedidoId, DatosEstado datos, ClaimsPrincipal usuario,
            ServicioPedidos pedidos, CancellationToken cancelacion) =>
        {
            await pedidos.CambiarEstado(pedidoId, datos.Accion ?? throw new ExcepcionNegocio("Seleccioná una acción."),
                cancelacion, usuario.FindFirstValue(CuentaPersonal.VEHICULO));
            return Results.NoContent();
        });
    }
}
