using Microsoft.AspNetCore.Authentication;
using PetaloVerde.Api.Seguridad;

namespace PetaloVerde.Api.Http;

internal static class RutasAcceso
{
    internal static void Configurar(RouteGroupBuilder api, RouteGroupBuilder apiPersonal)
    {
        api.MapPost("/login", (DatosAcceso datos, CuentaPersonal personal, HttpContext contexto, TimeProvider reloj) =>
            personal.IniciarSesion(datos, contexto, reloj)).RequireRateLimiting("login");
        apiPersonal.MapGet("/session", (HttpContext contexto) => new { Correo = contexto.User.Identity!.Name });
        apiPersonal.MapPost("/logout", async (HttpContext contexto) =>
        {
            await contexto.SignOutAsync();
            return Results.NoContent();
        });
    }
}
