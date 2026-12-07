using PetaloVerde.Nucleo.Dominio;

namespace PetaloVerde.Nucleo.Aplicacion.Solicitudes;

public sealed record SolicitudPedido(Guid ClaveConfirmacion, int ClienteId, string? Canal, ArticuloPedido?[]? Elementos, DatosEntrega? Entrega);
