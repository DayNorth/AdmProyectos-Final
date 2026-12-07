namespace PetaloVerde.Nucleo.Aplicacion.Resultados;

public sealed record PuntoDemanda(DateOnly Semana, long? Cantidad, string? Origen, string? Evento);
