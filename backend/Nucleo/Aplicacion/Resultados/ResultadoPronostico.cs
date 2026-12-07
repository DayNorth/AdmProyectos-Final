namespace PetaloVerde.Nucleo.Aplicacion.Resultados;

public sealed record ResultadoPronostico(DateOnly Hoy, DateOnly Corte, int Horizonte, IReadOnlyList<PronosticoProducto> Elementos, DateOnly Inicio);
