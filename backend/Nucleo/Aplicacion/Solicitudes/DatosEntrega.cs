namespace PetaloVerde.Nucleo.Aplicacion.Solicitudes;

public sealed record DatosEntrega(string? Direccion, DateOnly FechaProgramada,
    double? Latitud = null, double? Longitud = null, TimeOnly? VentanaInicio = null, TimeOnly? VentanaFin = null,
    string? Franja = null, TimeOnly? HoraProgramada = null);
