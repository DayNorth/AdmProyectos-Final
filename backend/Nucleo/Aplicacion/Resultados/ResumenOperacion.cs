namespace PetaloVerde.Nucleo.Aplicacion.Resultados;

public sealed record ResumenOperacion(int EntregasRealizadas, int EntregasConHorario, int EntregasATiempo,
    int RutasComparadas, int MinutosAhorrados, double KilometrosAhorrados, double LitrosAhorrados,
    int UnidadesMermadas, int UnidadesRecibidas, int UnidadesMermadasAnterior, int UnidadesRecibidasAnterior);

// Un movimiento de flores: unidades recibidas o descartadas en una fecha.
public sealed record MovimientoFlor(DateOnly Fecha, int Cantidad);
