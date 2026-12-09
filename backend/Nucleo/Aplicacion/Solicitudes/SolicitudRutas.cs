namespace PetaloVerde.Nucleo.Aplicacion.Solicitudes;

public sealed record SolicitudRutas(DateOnly Fecha, string? Franja, string?[]? Vehiculos);
