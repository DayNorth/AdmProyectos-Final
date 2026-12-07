using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace PetaloVerde.Api.Seguridad;

internal static class ConfiguracionAcceso
{
    internal static void Registrar(WebApplicationBuilder constructor)
    {
        var correo = constructor.Configuration["Staff:Email"] ?? "personal@petaloverde.test";
        var contrasena = constructor.Configuration["Staff:Password"];
        if (string.IsNullOrWhiteSpace(contrasena) || contrasena.Length < 12)
            throw new InvalidOperationException("Configurá Staff__Password con al menos 12 caracteres.");
        constructor.Services.AddSingleton(new CuentaPersonal(correo, contrasena));

        constructor.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(opciones =>
        {
            opciones.Cookie.Name = "PetaloVerde.Session";
            opciones.Cookie.HttpOnly = true;
            opciones.Cookie.SameSite = SameSiteMode.Strict;
            opciones.Cookie.SecurePolicy = constructor.Configuration.GetValue("Staff:SecureCookie", true)
                ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;
            opciones.SlidingExpiration = false;
            opciones.Events.OnRedirectToLogin = contexto =>
            {
                contexto.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };
        });
        constructor.Services.AddAuthorization();
        constructor.Services.AddRateLimiter(opciones =>
        {
            opciones.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            opciones.AddPolicy("login", contexto => RateLimitPartition.GetFixedWindowLimiter(
                contexto.Connection.RemoteIpAddress?.ToString() ?? "local",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 12, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
        });
    }
}
