using PetaloVerde.Api.Seguridad;

namespace PetaloVerde.Api.Http;

internal static class RutasPiloto
{
    internal static void Configurar(WebApplication aplicacion)
    {
        var api = aplicacion.MapGroup("/api");
        // apiSesion admite cualquier cuenta; todo lo del personal exige su rol.
        var apiSesion = api.MapGroup("").RequireAuthorization();
        var apiPersonal = api.MapGroup("").RequireAuthorization(politica => politica.RequireRole(CuentaPersonal.PERSONAL));
        RutasAcceso.Configurar(api, apiSesion);
        var apiRepartidor = api.MapGroup("").RequireAuthorization(politica => politica.RequireRole(CuentaPersonal.REPARTIDOR));
        RutasReparto.Configurar(apiSesion, apiRepartidor);
        RutasClientes.Configurar(apiPersonal);
        RutasInventario.Configurar(apiPersonal);
        RutasPedidos.Configurar(apiPersonal);
        RutasEntregas.Configurar(apiPersonal);
        RutasReportes.Configurar(apiPersonal);
    }
}
