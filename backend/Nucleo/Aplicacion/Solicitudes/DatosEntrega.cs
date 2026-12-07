namespace PetaloVerde.Nucleo.Aplicacion.Solicitudes;

public sealed record DatosEntrega(string? Direccion, DateOnly FechaProgramada, TimeOnly? HoraProgramada, string? Responsable);
