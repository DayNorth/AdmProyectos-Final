using System.Security.Claims;
using System.Threading.RateLimiting;
using PetaloVerde.Nucleo.Dominio;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace PetaloVerde.Api.Seguridad;

internal static class ConfiguracionAcceso
{
    internal static void Registrar(WebApplicationBuilder constructor)
    {
        var correo = constructor.Configuration["Personal:Correo"] ?? "personal@petaloverde.test";
        var contrasena = constructor.Configuration["Personal:Contrasena"];
        if (string.IsNullOrWhiteSpace(contrasena) || contrasena.Length < 12)
            throw new InvalidOperationException("Configurá Personal__Contrasena con al menos 12 caracteres.");
        constructor.Services.AddSingleton(new CuentaPersonal(correo, contrasena, CuentaPersonal.PERSONAL));

        // Una cuenta de reparto por vehículo; sin contraseña no existe.
        var correos = new List<string> { correo };
        foreach (var vehiculo in FranjaReparto.VEHICULOS)
        {
            var contrasenaReparto = constructor.Configuration[$"Repartidores:{vehiculo}:Contrasena"];
            if (string.IsNullOrWhiteSpace(contrasenaReparto))
                continue;
            var correoReparto = constructor.Configuration[$"Repartidores:{vehiculo}:Correo"]
                ?? $"repartidor.{vehiculo.ToLowerInvariant()}@petaloverde.test";
            if (contrasenaReparto.Length < 12 || correos.Contains(correoReparto, StringComparer.OrdinalIgnoreCase))
                throw new InvalidOperationException($"Repartidores__{vehiculo} requiere una contraseña de 12 caracteres y un correo que no use otra cuenta.");
            correos.Add(correoReparto);
            constructor.Services.AddSingleton(new CuentaPersonal(correoReparto, contrasenaReparto, CuentaPersonal.REPARTIDOR, vehiculo));
        }

        constructor.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(opciones =>
        {
            opciones.Cookie.Name = "PetaloVerde.Sesion";
            opciones.Cookie.HttpOnly = true;
            opciones.Cookie.SameSite = SameSiteMode.Strict;
            opciones.Cookie.SecurePolicy = constructor.Configuration.GetValue("Personal:CookieSegura", true)
                ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;
            opciones.SlidingExpiration = false;
            opciones.Events.OnRedirectToLogin = contexto =>
            {
                contexto.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };
            opciones.Events.OnRedirectToAccessDenied = contexto =>
            {
                contexto.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
            // Las sesiones emitidas antes de existir los roles deben volver a ingresar.
            opciones.Events.OnValidatePrincipal = contexto =>
            {
                if (contexto.Principal?.HasClaim(claim => claim.Type == ClaimTypes.Role) != true
                    || contexto.Principal.IsInRole(CuentaPersonal.REPARTIDOR) && !contexto.Principal.HasClaim(claim => claim.Type == CuentaPersonal.VEHICULO))
                    contexto.RejectPrincipal();
                return Task.CompletedTask;
            };
        });
        constructor.Services.AddAuthorization();
        constructor.Services.AddRateLimiter(opciones =>
        {
            opciones.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            opciones.AddPolicy("acceso", contexto => RateLimitPartition.GetFixedWindowLimiter(
                contexto.Connection.RemoteIpAddress?.ToString() ?? "local",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 12, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
        });
    }
}
