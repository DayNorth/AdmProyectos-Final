using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using PetaloVerde.Api.Seguridad;

namespace PetaloVerde.Api.Http;

internal static class RutasAcceso
{
    internal static void Configurar(RouteGroupBuilder api, RouteGroupBuilder apiSesion)
    {
        api.MapPost("/ingresar", (DatosAcceso datos, IEnumerable<CuentaPersonal> cuentas, HttpContext contexto, TimeProvider reloj) =>
            // Un correo desconocido igual verifica una contraseña, y IniciarSesion lo rechaza.
            (cuentas.FirstOrDefault(cuenta => string.Equals(datos.Correo?.Trim(), cuenta.Correo, StringComparison.OrdinalIgnoreCase))
                ?? cuentas.First()).IniciarSesion(datos, contexto, reloj)).RequireRateLimiting("acceso");
        apiSesion.MapGet("/sesion", (HttpContext contexto) =>
            new
            {
                Correo = contexto.User.Identity!.Name, Rol = contexto.User.FindFirstValue(ClaimTypes.Role),
                Vehiculo = contexto.User.FindFirstValue(CuentaPersonal.VEHICULO),
            });
        apiSesion.MapPost("/salir", async (HttpContext contexto) =>
        {
            await contexto.SignOutAsync();
            return Results.NoContent();
        });
    }
}
