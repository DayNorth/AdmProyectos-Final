namespace PetaloVerde.Api.Http;

internal static class RutasPiloto
{
    internal static void Configurar(WebApplication aplicacion)
    {
        var api = aplicacion.MapGroup("/api");
        var apiPersonal = api.MapGroup("").RequireAuthorization();
        RutasAcceso.Configurar(api, apiPersonal);
        RutasClientes.Configurar(apiPersonal);
        RutasInventario.Configurar(apiPersonal);
        RutasPedidos.Configurar(apiPersonal);
        RutasEntregas.Configurar(apiPersonal);
        RutasReportes.Configurar(apiPersonal);
    }
}
