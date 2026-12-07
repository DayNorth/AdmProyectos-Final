using Microsoft.EntityFrameworkCore;

namespace PetaloVerde.Api.Persistencia;

internal sealed record Proveedor(int Id, string Nombre, string Telefono, string Correo, string Ubicacion);
