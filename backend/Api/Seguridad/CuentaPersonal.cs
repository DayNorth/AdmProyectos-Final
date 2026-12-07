using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;

namespace PetaloVerde.Api.Seguridad;

internal sealed class CuentaPersonal
{
    private readonly PasswordHasher<CuentaPersonal> generadorHash = new();
    private readonly string hashContrasena;
    internal string Correo { get; }

    internal CuentaPersonal(string correo, string contrasena)
    {
        Correo = correo;
        hashContrasena = generadorHash.HashPassword(this, contrasena);
    }

    internal async Task<IResult> IniciarSesion(DatosAcceso datos, HttpContext contexto, TimeProvider reloj)
    {
        if (datos.Contrasena is not { Length: > 0 and <= 256 }
            || generadorHash.VerifyHashedPassword(this, hashContrasena, datos.Contrasena) == PasswordVerificationResult.Failed
            || !string.Equals(datos.Correo?.Trim(), Correo, StringComparison.OrdinalIgnoreCase))
            return Results.Problem("El correo o la contraseña son incorrectos.", statusCode: 401);

        var identidad = new ClaimsIdentity([new Claim(ClaimTypes.Name, Correo)], CookieAuthenticationDefaults.AuthenticationScheme);
        await contexto.SignInAsync(new ClaimsPrincipal(identidad), new AuthenticationProperties
        {
            IsPersistent = datos.Recordarme,
            ExpiresUtc = reloj.GetUtcNow().AddHours(datos.Recordarme ? 168 : 8)
        });
        return Results.Ok(new { Correo });
    }
}
