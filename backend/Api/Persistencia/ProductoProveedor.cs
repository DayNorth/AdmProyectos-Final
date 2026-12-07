using Microsoft.EntityFrameworkCore;

namespace PetaloVerde.Api.Persistencia;

internal sealed record ProductoProveedor(int Id, int ProductoId, int ProveedorId);
