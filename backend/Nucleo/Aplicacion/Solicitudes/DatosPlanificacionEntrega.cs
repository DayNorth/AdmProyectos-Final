namespace PetaloVerde.Nucleo.Aplicacion.Solicitudes;

public sealed record DatosPlanificacionEntrega(double? Latitud, double? Longitud, TimeOnly? VentanaInicio, TimeOnly? VentanaFin,
    string? Franja = null);
