namespace PetaloVerde.Nucleo.Aplicacion.Solicitudes;

public sealed record SolicitudRutas(DateOnly Fecha, TimeOnly? Salida, TimeOnly? RegresoLimite, string?[]? Vehiculos);
