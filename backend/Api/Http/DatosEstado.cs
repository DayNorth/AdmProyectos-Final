using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Api.Http;

internal sealed record DatosEstado(AccionPedido? Accion, string? Responsable = null, string? Vehiculo = null);
