using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;

namespace PetaloVerde.Api.Seguridad;

internal sealed class CuentaPersonal
{
    internal const string PERSONAL = "personal";
    internal const string REPARTIDOR = "repartidor";
    internal const string VEHICULO = "vehiculo";

    private readonly PasswordHasher<CuentaPersonal> generadorHash = new();
    private readonly string hashContrasena;
    internal string Correo { get; }
    internal string Rol { get; }
    internal string? Vehiculo { get; }

    internal CuentaPersonal(string correo, string contrasena, string rol, string? vehiculo = null)
    {
        Correo = correo;
        Rol = rol;
        Vehiculo = vehiculo;
        hashContrasena = generadorHash.HashPassword(this, contrasena);
    }

    internal async Task<IResult> IniciarSesion(DatosAcceso datos, HttpContext contexto, TimeProvider reloj)
    {
        if (datos.Contrasena is not { Length: > 0 and <= 256 }
            || generadorHash.VerifyHashedPassword(this, hashContrasena, datos.Contrasena) == PasswordVerificationResult.Failed
            || !string.Equals(datos.Correo?.Trim(), Correo, StringComparison.OrdinalIgnoreCase))
            return Results.Problem("El correo o la contraseña son incorrectos.", statusCode: 401);

        var identidad = new ClaimsIdentity([new Claim(ClaimTypes.Name, Correo), new Claim(ClaimTypes.Role, Rol)], CookieAuthenticationDefaults.AuthenticationScheme);
        if (Vehiculo is not null)
            identidad.AddClaim(new Claim(VEHICULO, Vehiculo));
        await contexto.SignInAsync(new ClaimsPrincipal(identidad), new AuthenticationProperties
        {
            IsPersistent = datos.Recordarme,
            ExpiresUtc = reloj.GetUtcNow().AddHours(datos.Recordarme ? 168 : 8)
        });
        return Results.Ok(new { Correo, Rol, Vehiculo });
    }
}
