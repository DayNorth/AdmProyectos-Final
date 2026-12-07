using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;

namespace PetaloVerde.Api.Seguridad;

internal sealed record DatosAcceso(string? Correo, string? Contrasena, bool Recordarme);
